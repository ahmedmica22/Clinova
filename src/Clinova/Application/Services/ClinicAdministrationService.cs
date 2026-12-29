using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Administrator use cases: clinics, specialties, staff assignment and doctor review.
public sealed class ClinicAdministrationService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    public async Task<AdminCatalogView> GetAdminCatalogAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, "Admin", ct);
        var clinics = await db.Clinics.AsNoTracking().OrderBy(c => c.Name).Select(c => new AdminClinicView(
            c.Id, c.Name, c.Description, c.Governorate, c.Area, c.Address, c.PhoneNumber, c.IsActive,
            db.ClinicWorkingHours.Where(h => h.ClinicId == c.Id)
                .Select(h => new WorkingHoursView(h.DayOfWeek, h.OpeningTime, h.ClosingTime)).ToList()))
            .ToListAsync(ct);
        var specialties = await db.Specialties.AsNoTracking().OrderBy(s => s.Name)
            .Select(s => new AdminSpecialtyView(s.Id, s.Name, s.Description, s.IsActive)).ToListAsync(ct);
        var receptionists = await (from r in db.Receptionists.AsNoTracking()
            join u in db.UserAccounts on r.UserId equals u.Id
            select new AdminReceptionistView(r.Id, r.ClinicId, u.FirstName + " " + u.LastName)).ToListAsync(ct);
        return new(clinics, specialties, receptionists);
    }

    public async Task<PageResult<UserSummary>> ListUsersAsync(ClaimsPrincipal actor, string? role,
        int page, int pageSize, CancellationToken ct)
    {
        if (page is < 1 or > 100000 || pageSize is < 1 or > 100) throw new ArgumentException("Invalid paging.");
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, "Admin", ct);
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

    public async Task<IReadOnlyList<DoctorReviewItem>> GetReviewQueueAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, "Admin", ct);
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

    public async Task ReviewDoctorAsync(ClaimsPrincipal actor, int doctorId, bool approved,
        int? clinicId, string? reason, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var reviewer = await db.RequireRoleAsync(actor, "Admin", ct);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var doctor = await db.Doctors.SingleOrDefaultAsync(d => d.Id == doctorId, ct) ?? throw new KeyNotFoundException();
        if (approved && (clinicId is null ||
            !await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct) ||
            !await db.DoctorVerificationDocuments.AnyAsync(d => d.DoctorId == doctorId, ct) ||
            !await db.UserAccounts.AnyAsync(u => u.Id == doctor.UserId && u.IsActive, ct)))
            throw new InvalidOperationException("Approval requires an active account, clinic and verification document.");
        if (doctor.ClinicId != clinicId && await HasFutureBookingsAsync(db, doctorId, null, ct))
            throw new InvalidOperationException("Resolve future bookings before transferring the doctor.");
        doctor.Review(approved, clinicId, reason, reviewer, clock.GetUtcNow());
        db.Audit(reviewer, approved ? "DoctorApproved" : "DoctorRejected", nameof(Doctor), doctor.Id, clock.GetUtcNow());
        db.Notifications.Add(new Notification(doctor.UserId, null, "Doctor verification",
            approved ? "Your verification was approved." : "Your verification was rejected. Review your profile.",
            NotificationType.DoctorVerificationUpdated, false, clock.GetUtcNow(), null, null,
            DeliveryStatus.NotRequired, 0, null, null));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task AssignClinicAsync(ClaimsPrincipal actor, int doctorId, int clinicId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var doctor = await db.Doctors.SingleOrDefaultAsync(d => d.Id == doctorId, ct) ?? throw new KeyNotFoundException();
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct)) throw new KeyNotFoundException();
        if (doctor.VerificationStatus != DoctorVerificationStatus.Approved)
            throw new InvalidOperationException("Approve the doctor before transfer.");
        if (doctor.ClinicId != clinicId && await HasFutureBookingsAsync(db, doctorId, null, ct))
            throw new InvalidOperationException("Resolve future bookings before transferring the doctor.");
        doctor.AssignClinic(clinicId);
        db.Audit(adminId, "DoctorTransferred", nameof(Doctor), doctor.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task AssignReceptionistAsync(ClaimsPrincipal actor, int receptionistId, int clinicId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct)) throw new KeyNotFoundException();
        var receptionist = await db.Receptionists.SingleOrDefaultAsync(r => r.Id == receptionistId, ct)
            ?? throw new KeyNotFoundException();
        receptionist.AssignClinic(clinicId);
        db.Audit(adminId, "ReceptionistAssigned", nameof(Receptionist), receptionist.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> SaveClinicAsync(ClaimsPrincipal actor, int? id, ClinicDetails details, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
        if (string.IsNullOrWhiteSpace(details.Name) || string.IsNullOrWhiteSpace(details.Governorate) ||
            string.IsNullOrWhiteSpace(details.Area) || string.IsNullOrWhiteSpace(details.Address) ||
            string.IsNullOrWhiteSpace(details.PhoneNumber))
            throw new ArgumentException("Clinic details are required.");
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        Clinic clinic;
        if (id is null)
        {
            clinic = new Clinic(details.Name, details.Description, details.Governorate, details.Area,
                details.Address, details.PhoneNumber, details.IsActive, clock.GetUtcNow());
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
        db.Audit(adminId, id is null ? "ClinicCreated" : "ClinicUpdated", nameof(Clinic), clinic.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return clinic.Id;
    }

    public async Task<int> SaveSpecialtyAsync(ClaimsPrincipal actor, int? id, string name,
        string? description, bool active, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
        if (string.IsNullOrWhiteSpace(name) || name.Length > 450) throw new ArgumentException("Invalid specialty name.");
        var specialty = id is null ? new Specialty(name, description, active) :
            await db.Specialties.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw new KeyNotFoundException();
        if (await db.Specialties.AnyAsync(s => s.Name == name && s.Id != (id ?? 0), ct))
            throw new InvalidOperationException("Specialty already exists.");
        specialty.Update(name, description, active);
        if (id is null) db.Specialties.Add(specialty);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.SaveChangesAsync(ct);
        db.Audit(adminId, id is null ? "SpecialtyCreated" : "SpecialtyUpdated", nameof(Specialty), specialty.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return specialty.Id;
    }

    public async Task SetWorkingHoursAsync(ClaimsPrincipal actor, int clinicId,
        IReadOnlyList<WorkingHoursInput> hours, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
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
        db.Audit(adminId, "ClinicHoursChanged", nameof(Clinic), clinicId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private Task<bool> HasFutureBookingsAsync(IClinovaDbContext db, int? doctorId, int? clinicId, CancellationToken ct)
    {
        var today = ClinicTime.DateOf(clock.GetUtcNow());
        return (from a in db.Appointments
                join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
                where s.Date >= today && (doctorId == null || s.DoctorId == doctorId) &&
                      (clinicId == null || s.ClinicId == clinicId) &&
                      (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.CheckedIn ||
                       a.Status == AppointmentStatus.InConsultation)
                select a.Id).AnyAsync(ct);
    }
}
