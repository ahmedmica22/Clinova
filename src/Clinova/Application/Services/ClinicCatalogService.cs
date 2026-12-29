using System.Security.Claims;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Clinova.Application.Services;

public sealed record ClinicDetails(string Name, string? Description, string Governorate, string Area,
    string Address, string PhoneNumber, bool IsActive);
public sealed record DoctorDetails(int SpecialtyId, string? Biography, string Qualifications,
    int YearsOfExperience, decimal ConsultationFee, decimal FollowUpFee, int FollowUpValidDays);
public sealed record DoctorSearch(string? Name, int? SpecialtyId, string? Governorate, string? Area,
    int? ClinicId, decimal? MaxFee, double? MinRating, bool AvailableOnly = false,
    string Sort = "fee", int Page = 1, int PageSize = 20);
public sealed record DoctorResult(int Id, string Name, int SpecialtyId, string Specialty,
    int ClinicId, string Clinic, string Governorate, string Area, string? Biography,
    string Qualifications, int YearsOfExperience, bool HasPhoto,
    decimal ConsultationFee, decimal FollowUpFee, int FollowUpValidDays, double? Rating,
    bool Available, DateOnly? NextAvailableDate);
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
public sealed record ClinicOption(int Id, string Name);
public sealed record UserSummary(string UserId, string Name, string? Email, string Role, bool IsActive);
public sealed record WorkingHoursInput(DayOfWeek Day, TimeOnly Opening, TimeOnly Closing);
public sealed record ReviewDocument(int Id, VerificationDocumentType Type, DateTimeOffset UploadedAt);
public sealed record DoctorReviewItem(int Id, string Name, DoctorVerificationStatus Status,
    int? ClinicId, string Qualifications, string? Reason, IReadOnlyList<ReviewDocument> Documents);

public sealed class ClinicCatalogService(
    IClinovaDbContextFactory factory, IVerificationDocumentStore documents)
{
    public async Task AssignReceptionistAsync(ClaimsPrincipal actor, int receptionistId, int clinicId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await RequireRoleAsync(db, actor, "Admin", ct);
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct)) throw new KeyNotFoundException();
        var receptionist = await db.Receptionists.SingleOrDefaultAsync(r => r.Id == receptionistId, ct)
            ?? throw new KeyNotFoundException();
        receptionist.AssignClinic(clinicId);
        db.Audit(adminId, "ReceptionistAssigned", nameof(Receptionist), receptionist.Id);
        await db.SaveChangesAsync(ct);
    }

    public async Task<object> GetAdminCatalogAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await RequireRoleAsync(db, actor, "Admin", ct);
        var clinics = await db.Clinics.AsNoTracking().OrderBy(c => c.Name).Select(c => new
        {
            c.Id, c.Name, c.Description, c.Governorate, c.Area, c.Address, c.PhoneNumber, c.IsActive,
            Hours = db.ClinicWorkingHours.Where(h => h.ClinicId == c.Id)
                .Select(h => new { h.DayOfWeek, h.OpeningTime, h.ClosingTime }).ToList()
        }).ToListAsync(ct);
        var specialties = await db.Specialties.AsNoTracking().OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.Name, s.Description, s.IsActive }).ToListAsync(ct);
        var receptionists = await (from r in db.Receptionists.AsNoTracking()
            join u in db.UserAccounts on r.UserId equals u.Id
            select new { r.Id, r.ClinicId, Name = u.FirstName + " " + u.LastName }).ToListAsync(ct);
        return new { clinics, specialties, receptionists };
    }
    public async Task<IReadOnlyList<DoctorReviewItem>> GetReviewQueueAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await RequireRoleAsync(db, actor, "Admin", ct);
        var doctors = await (from doctor in db.Doctors.AsNoTracking()
            join user in db.UserAccounts on doctor.UserId equals user.Id
            where doctor.VerificationStatus == DoctorVerificationStatus.Pending ||
                  doctor.VerificationStatus == DoctorVerificationStatus.Rejected
            orderby doctor.Id
            select new { doctor.Id, Name = user.FirstName + " " + user.LastName, doctor.VerificationStatus,
                doctor.ClinicId, doctor.Qualifications, doctor.RejectionReason }).Take(100).ToListAsync(ct);
        var ids = doctors.Select(d => d.Id).ToArray();
        var docs = await db.DoctorVerificationDocuments.AsNoTracking().Where(d => ids.Contains(d.DoctorId))
            .Select(d => new { d.DoctorId, Document = new ReviewDocument(d.Id, d.DocumentType, d.UploadedAt) })
            .ToListAsync(ct);
        return doctors.Select(d => new DoctorReviewItem(d.Id, d.Name, d.VerificationStatus, d.ClinicId,
            d.Qualifications, d.RejectionReason, docs.Where(doc => doc.DoctorId == d.Id)
                .Select(doc => doc.Document).ToList())).ToList();
    }

    public async Task<DoctorReviewItem> GetOwnReviewAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await RequireRoleAsync(db, actor, "Doctor", ct);
        var doctor = await db.Doctors.AsNoTracking().SingleAsync(d => d.UserId == userId, ct);
        var docs = await db.DoctorVerificationDocuments.AsNoTracking().Where(d => d.DoctorId == doctor.Id)
            .Select(d => new ReviewDocument(d.Id, d.DocumentType, d.UploadedAt)).ToListAsync(ct);
        return new(doctor.Id, "", doctor.VerificationStatus, doctor.ClinicId, doctor.Qualifications,
            doctor.RejectionReason, docs);
    }

    public async Task SelectClinicAsync(ClaimsPrincipal actor, int clinicId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var id = await RequireRoleAsync(db, actor, "Doctor", ct);
        var doctor = await db.Doctors.SingleAsync(d => d.UserId == id, ct);
        if (doctor.VerificationStatus == DoctorVerificationStatus.Approved)
            throw new InvalidOperationException("An administrator must transfer approved doctors.");
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct)) throw new KeyNotFoundException();
        doctor.AssignClinic(clinicId);
        await db.SaveChangesAsync(ct);
    }

    public async Task UploadDocumentAsync(ClaimsPrincipal actor, VerificationDocumentType type,
        Stream content, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var id = await RequireRoleAsync(db, actor, "Doctor", ct);
        var doctor = await db.Doctors.SingleAsync(d => d.UserId == id, ct);
        if (doctor.VerificationStatus == DoctorVerificationStatus.Approved || !Enum.IsDefined(type))
            throw new InvalidOperationException("Document submission is unavailable.");
        using var buffer = await ReadLimitedAsync(content, 5 * 1024 * 1024, ct);
        var bytes = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
        var extension = bytes.StartsWith("%PDF-"u8) ? ".pdf" :
            bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }) ? ".png" :
            bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff }) ? ".jpg" :
            throw new ArgumentException("Only PDF, PNG and JPEG documents are accepted.");
        var reference = await documents.SaveAsync(buffer, extension, ct);
        try
        {
            db.DoctorVerificationDocuments.Add(new DoctorVerificationDocument(doctor.Id, type, reference, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await documents.DeleteAsync(reference);
            throw;
        }
    }

    public async Task<(Stream Content, string ContentType)> OpenDocumentAsync(
        ClaimsPrincipal actor, int documentId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var admin = false;
        try { await RequireRoleAsync(db, actor, "Admin", ct); admin = true; }
        catch (UnauthorizedAccessException) { }
        var userId = admin ? null : await RequireRoleAsync(db, actor, "Doctor", ct);
        var reference = await (from doc in db.DoctorVerificationDocuments
            join doctor in db.Doctors on doc.DoctorId equals doctor.Id
            where doc.Id == documentId && (admin || doctor.UserId == userId)
            select doc.FileUrl).SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
        var contentType = Path.GetExtension(reference) switch
        {
            ".pdf" => "application/pdf", ".png" => "image/png", ".jpg" => "image/jpeg",
            _ => "application/octet-stream"
        };
        return (await documents.OpenAsync(reference, ct), contentType);
    }

    public async Task<PageResult<UserSummary>> ListUsersAsync(ClaimsPrincipal actor, string? role,
        int page, int pageSize, CancellationToken ct)
    {
        if (page is < 1 or > 100000 || pageSize is < 1 or > 100) throw new ArgumentException("Invalid paging.");
        await using var db = await factory.CreateAsync(ct);
        await RequireRoleAsync(db, actor, "Admin", ct);
        var query = from user in db.UserAccounts
                    join membership in db.UserRoleNames on user.Id equals membership.UserId
                    select new { user.Id, user.FirstName, user.LastName, user.Email, membership.NormalizedName, user.IsActive };
        if (!string.IsNullOrWhiteSpace(role))
        {
            var normalized = role.ToUpperInvariant();
            query = query.Where(u => u.NormalizedName == normalized);
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(u => u.LastName).ThenBy(u => u.Id).ThenBy(u => u.NormalizedName)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(items.Select(u => new UserSummary(u.Id, u.FirstName + " " + u.LastName, u.Email,
            u.NormalizedName, u.IsActive)).ToList(), total, page, pageSize);
    }

    public async Task UploadPhotoAsync(ClaimsPrincipal actor, Stream content, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await RequireRoleAsync(db, actor, "Doctor", ct);
        using var buffer = await ReadLimitedAsync(content, 2 * 1024 * 1024, ct);
        var bytes = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
        var extension = bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }) ? ".png" :
            bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff }) ? ".jpg" :
            throw new ArgumentException("Only PNG and JPEG photos are accepted.");
        var reference = await documents.SaveAsync(buffer, extension, ct);
        string? previous;
        try
        {
            previous = await db.SetProfileImageAsync(userId, reference, ct);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await documents.DeleteAsync(reference);
            throw;
        }
        if (previous is not null) await documents.DeleteAsync(previous);
    }

    public async Task<(Stream Content, string ContentType)> OpenPhotoAsync(int doctorId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var reference = await (from doctor in db.Doctors
            join user in db.UserAccounts on doctor.UserId equals user.Id
            where doctor.Id == doctorId && doctor.VerificationStatus == DoctorVerificationStatus.Approved && user.IsActive
            select user.ProfileImageReference).SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
        return (await documents.OpenAsync(reference, ct),
            Path.GetExtension(reference) == ".png" ? "image/png" : "image/jpeg");
    }

    private static async Task<MemoryStream> ReadLimitedAsync(Stream content, int limit, CancellationToken ct)
    {
        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > limit) throw new ArgumentException($"File exceeds {limit / (1024 * 1024)} MB.");
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }
        buffer.Position = 0;
        return buffer;
    }

    public async Task<PageResult<DoctorResult>> SearchAsync(DoctorSearch search, CancellationToken ct)
    {
        if (search.Page < 1 || search.PageSize is < 1 or > 100 || search.Page > 100000 ||
            search.MinRating is < 0 or > 5 || search.MaxFee is < 0)
            throw new ArgumentException("Invalid search parameters.");
        await using var db = await factory.CreateAsync(ct);
        var localNow = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow,
            OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo").DateTime;
        var today = DateOnly.FromDateTime(localNow);
        var time = TimeOnly.FromDateTime(localNow);
        var availableSessions = db.WorkingSessions.Where(s =>
            (s.Date > today || s.Date == today && s.EndTime > time) &&
            s.Status == WorkingSessionStatus.Scheduled &&
            (s.BookingType == BookingType.FixedTimeSlot
                ? db.AppointmentSlots.Any(slot => slot.WorkingSessionId == s.Id && !slot.IsBlocked &&
                    (s.Date > today || slot.StartTime > time) &&
                    !db.Appointments.Any(a => a.AppointmentSlotId == slot.Id &&
                        a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.NoShow))
                : db.Appointments.Count(a => a.WorkingSessionId == s.Id &&
                    a.Status != AppointmentStatus.Cancelled) < s.MaxCapacity));
        var query = from doctor in db.Doctors.AsNoTracking()
            join user in db.UserAccounts on doctor.UserId equals user.Id
            join clinic in db.Clinics on doctor.ClinicId equals clinic.Id
            join specialty in db.Specialties on doctor.SpecialtyId equals specialty.Id
            where doctor.VerificationStatus == DoctorVerificationStatus.Approved &&
                  user.IsActive && clinic.IsActive && specialty.IsActive
            select new DoctorSearchRow
            {
                Id = doctor.Id, Name = user.FirstName + " " + user.LastName, SpecialtyId = specialty.Id,
                Specialty = specialty.Name, ClinicId = clinic.Id, Clinic = clinic.Name,
                Governorate = clinic.Governorate, Area = clinic.Area, Biography = doctor.Biography,
                Qualifications = doctor.Qualifications, YearsOfExperience = doctor.YearsOfExperience,
                HasPhoto = user.ProfileImageReference != null,
                ConsultationFee = doctor.ConsultationFee, FollowUpFee = doctor.FollowUpFee,
                FollowUpValidDays = doctor.FollowUpValidDays,
                Rating = (from review in db.Reviews
                 join appointment in db.Appointments on review.AppointmentId equals appointment.Id
                 join session in db.WorkingSessions on appointment.WorkingSessionId equals session.Id
                 where session.DoctorId == doctor.Id && review.IsVisible
                 select (double?)review.Rating).Average(),
                Available = availableSessions.Any(s => s.DoctorId == doctor.Id && s.ClinicId == clinic.Id),
                NextAvailableDate = availableSessions.Where(s => s.DoctorId == doctor.Id && s.ClinicId == clinic.Id)
                    .Select(s => (DateOnly?)s.Date).Min()
            };
        if (!string.IsNullOrWhiteSpace(search.Name)) query = query.Where(d => d.Name.Contains(search.Name));
        if (search.SpecialtyId is not null) query = query.Where(d => d.SpecialtyId == search.SpecialtyId);
        if (!string.IsNullOrWhiteSpace(search.Governorate)) query = query.Where(d => d.Governorate == search.Governorate);
        if (!string.IsNullOrWhiteSpace(search.Area)) query = query.Where(d => d.Area == search.Area);
        if (search.ClinicId is not null) query = query.Where(d => d.ClinicId == search.ClinicId);
        if (search.MaxFee is not null) query = query.Where(d => d.ConsultationFee <= search.MaxFee);
        if (search.MinRating is not null) query = query.Where(d => d.Rating >= search.MinRating);
        if (search.AvailableOnly) query = query.Where(d => d.Available);
        var total = await query.CountAsync(ct);
        var sorted = search.Sort switch
        {
            "rating" => query.OrderByDescending(d => d.Rating).ThenBy(d => d.Id),
            "availability" => query.OrderByDescending(d => d.Available).ThenBy(d => d.Id),
            "earliest" => query.OrderBy(d => d.NextAvailableDate == null).ThenBy(d => d.NextAvailableDate).ThenBy(d => d.Id),
            "fee" => query.OrderBy(d => d.ConsultationFee).ThenBy(d => d.Id),
            _ => throw new ArgumentException("Unknown sort.")
        };
        var items = await sorted.Skip((search.Page - 1) * search.PageSize).Take(search.PageSize).ToListAsync(ct);
        return new(items.Select(d => new DoctorResult(d.Id, d.Name, d.SpecialtyId, d.Specialty,
            d.ClinicId, d.Clinic, d.Governorate, d.Area, d.Biography,
            d.Qualifications, d.YearsOfExperience, d.HasPhoto, d.ConsultationFee,
            d.FollowUpFee, d.FollowUpValidDays, d.Rating, d.Available, d.NextAvailableDate)).ToList(), total, search.Page, search.PageSize);
    }

    private sealed class DoctorSearchRow
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
        public int SpecialtyId { get; init; }
        public string Specialty { get; init; } = "";
        public int ClinicId { get; init; }
        public string Clinic { get; init; } = "";
        public string Governorate { get; init; } = "";
        public string Area { get; init; } = "";
        public string? Biography { get; init; }
        public string Qualifications { get; init; } = "";
        public int YearsOfExperience { get; init; }
        public bool HasPhoto { get; init; }
        public decimal ConsultationFee { get; init; }
        public decimal FollowUpFee { get; init; }
        public int FollowUpValidDays { get; init; }
        public double? Rating { get; init; }
        public bool Available { get; init; }
        public DateOnly? NextAvailableDate { get; init; }
    }

    internal static async Task<string> RequireRoleAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        string role, CancellationToken ct)
    {
        var id = actor.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? actor.FindFirst("sub")?.Value;
        if (actor.Identity?.IsAuthenticated != true || id is null ||
            !await (from user in db.UserAccounts
                    join membership in db.UserRoleNames on user.Id equals membership.UserId
                    where user.Id == id && user.IsActive && membership.NormalizedName == role.ToUpper()
                    select user.Id).AnyAsync(ct))
            throw new UnauthorizedAccessException();
        return id;
    }

    public async Task<IReadOnlyList<ClinicOption>> GetClinicsAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        return await db.Clinics.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Name)
            .Select(c => new ClinicOption(c.Id, c.Name)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ClinicOption>> GetSpecialtiesAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        return await db.Specialties.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Name)
            .Select(s => new ClinicOption(s.Id, s.Name)).ToListAsync(ct);
    }

    public async Task<int> SaveClinicAsync(ClaimsPrincipal actor, int? id, ClinicDetails details, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await RequireRoleAsync(db, actor, "Admin", ct);
        if (string.IsNullOrWhiteSpace(details.Name) || string.IsNullOrWhiteSpace(details.Governorate) ||
            string.IsNullOrWhiteSpace(details.Area) || string.IsNullOrWhiteSpace(details.Address) ||
            string.IsNullOrWhiteSpace(details.PhoneNumber))
            throw new ArgumentException("Clinic details are required.");
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        Clinic clinic;
        if (id is null)
        {
            clinic = new Clinic(details.Name, details.Description, details.Governorate, details.Area,
                details.Address, details.PhoneNumber, details.IsActive, DateTimeOffset.UtcNow);
            db.Clinics.Add(clinic);
        }
        else
        {
            clinic = await db.Clinics.SingleOrDefaultAsync(c => c.Id == id, ct)
                ?? throw new KeyNotFoundException();
            if (!details.IsActive && await HasFutureBookingsAsync(db, null, id, ct))
                throw new InvalidOperationException("Resolve future bookings before deactivating the clinic.");
            clinic.Update(details.Name, details.Description, details.Governorate, details.Area,
                details.Address, details.PhoneNumber, details.IsActive);
        }
        await db.SaveChangesAsync(ct);
        db.Audit(adminId, id is null ? "ClinicCreated" : "ClinicUpdated", nameof(Clinic), clinic.Id);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return clinic.Id;
    }

    public async Task<int> SaveSpecialtyAsync(ClaimsPrincipal actor, int? id, string name,
        string? description, bool active, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await RequireRoleAsync(db, actor, "Admin", ct);
        if (string.IsNullOrWhiteSpace(name) || name.Length > 450) throw new ArgumentException("Invalid specialty name.");
        var specialty = id is null ? new Specialty(name, description, active) :
            await db.Specialties.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw new KeyNotFoundException();
        if (await db.Specialties.AnyAsync(s => s.Name == name && s.Id != (id ?? 0), ct))
            throw new InvalidOperationException("Specialty already exists.");
        specialty.Update(name, description, active);
        if (id is null) db.Specialties.Add(specialty);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.SaveChangesAsync(ct);
        db.Audit(adminId, id is null ? "SpecialtyCreated" : "SpecialtyUpdated", nameof(Specialty), specialty.Id);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return specialty.Id;
    }

    public async Task SetWorkingHoursAsync(ClaimsPrincipal actor, int clinicId,
        IReadOnlyList<WorkingHoursInput> hours, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await RequireRoleAsync(db, actor, "Admin", ct);
        if (hours.Any(h => !Enum.IsDefined(h.Day) || h.Closing <= h.Opening) ||
            hours.GroupBy(h => h.Day).Any(day => day.OrderBy(h => h.Opening)
                .Zip(day.OrderBy(h => h.Opening).Skip(1), (a, b) => a.Closing > b.Opening).Any(overlap => overlap)))
            throw new ArgumentException("Working intervals must be valid and must not overlap.");
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId, ct)) throw new KeyNotFoundException();
        if (await HasFutureBookingsAsync(db, null, clinicId, ct))
            throw new InvalidOperationException("Resolve future bookings before changing clinic hours.");
        db.ClinicWorkingHours.RemoveRange(await db.ClinicWorkingHours.Where(h => h.ClinicId == clinicId).ToListAsync(ct));
        db.ClinicWorkingHours.AddRange(hours.Select(h => new ClinicWorkingHour(clinicId, h.Day, h.Opening, h.Closing)));
        db.Audit(adminId, "ClinicHoursChanged", nameof(Clinic), clinicId);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task UpdateDoctorAsync(ClaimsPrincipal actor, DoctorDetails details, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await RequireRoleAsync(db, actor, "Doctor", ct);
        var doctor = await db.Doctors.SingleAsync(d => d.UserId == userId, ct);
        if (!await db.Specialties.AnyAsync(s => s.Id == details.SpecialtyId && s.IsActive, ct))
            throw new ArgumentException("Specialty is unavailable.");
        doctor.UpdateProfessionalDetails(details.SpecialtyId, details.Biography, details.Qualifications,
            details.YearsOfExperience, details.ConsultationFee, details.FollowUpFee, details.FollowUpValidDays);
        await db.SaveChangesAsync(ct);
    }

    public async Task SubmitReviewAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await RequireRoleAsync(db, actor, "Doctor", ct);
        var doctor = await db.Doctors.SingleAsync(d => d.UserId == userId, ct);
        if (doctor.VerificationStatus == DoctorVerificationStatus.Approved)
            throw new InvalidOperationException("Approved doctors do not need to resubmit.");
        if (!await db.DoctorVerificationDocuments.AnyAsync(d => d.DoctorId == doctor.Id, ct))
            throw new InvalidOperationException("A verification document is required.");
        doctor.SubmitForReview();
        await db.SaveChangesAsync(ct);
    }

    public async Task ReviewDoctorAsync(ClaimsPrincipal actor, int doctorId, bool approved,
        int? clinicId, string? reason, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var reviewer = await RequireRoleAsync(db, actor, "Admin", ct);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var doctor = await db.Doctors.SingleOrDefaultAsync(d => d.Id == doctorId, ct) ?? throw new KeyNotFoundException();
        if (approved && (clinicId is null ||
            !await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct) ||
            !await db.DoctorVerificationDocuments.AnyAsync(d => d.DoctorId == doctorId, ct) ||
            !await db.UserAccounts.AnyAsync(u => u.Id == doctor.UserId && u.IsActive, ct)))
            throw new InvalidOperationException("Approval requires an active account, clinic and verification document.");
        if (doctor.ClinicId != clinicId && await HasFutureBookingsAsync(db, doctorId, null, ct))
            throw new InvalidOperationException("Resolve future bookings before transferring the doctor.");
        doctor.Review(approved, clinicId, reason, reviewer, DateTimeOffset.UtcNow);
        db.Audit(reviewer, approved ? "DoctorApproved" : "DoctorRejected", nameof(Doctor), doctor.Id);
        db.Notifications.Add(new Notification(doctor.UserId, null, "Doctor verification",
            approved ? "Your verification was approved." : "Your verification was rejected. Review your profile.",
            NotificationType.DoctorVerificationUpdated, false, DateTimeOffset.UtcNow, null, null,
            DeliveryStatus.NotRequired, 0, null, null));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task AssignClinicAsync(ClaimsPrincipal actor, int doctorId, int clinicId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await RequireRoleAsync(db, actor, "Admin", ct);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var doctor = await db.Doctors.SingleOrDefaultAsync(d => d.Id == doctorId, ct) ?? throw new KeyNotFoundException();
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct)) throw new KeyNotFoundException();
        if (doctor.VerificationStatus != DoctorVerificationStatus.Approved)
            throw new InvalidOperationException("Approve the doctor before transfer.");
        if (doctor.ClinicId != clinicId && await HasFutureBookingsAsync(db, doctorId, null, ct))
            throw new InvalidOperationException("Resolve future bookings before transferring the doctor.");
        doctor.AssignClinic(clinicId);
        db.Audit(adminId, "DoctorTransferred", nameof(Doctor), doctor.Id);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static Task<bool> HasFutureBookingsAsync(IClinovaDbContext db, int? doctorId, int? clinicId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow,
            OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo").DateTime);
        return (from a in db.Appointments
                join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
                where s.Date >= today && (doctorId == null || s.DoctorId == doctorId) &&
                      (clinicId == null || s.ClinicId == clinicId) &&
                      (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.CheckedIn ||
                       a.Status == AppointmentStatus.InConsultation)
                select a.Id).AnyAsync(ct);
    }
}
