using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Public discovery of eligible doctors, clinics and specialties.
public sealed class DoctorSearchService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    public async Task<PageResult<DoctorResult>> SearchAsync(DoctorSearch search, CancellationToken ct)
    {
        if (search.Page < 1 || search.PageSize is < 1 or > 100 || search.Page > 100000 ||
            search.MinRating is < 0 or > 5 || search.MaxFee is < 0)
            throw new ArgumentException("Invalid search parameters.");
        await using var db = await factory.CreateAsync(ct);
        var localNow = ClinicTime.LocalDateTime(clock.GetUtcNow());
        var today = DateOnly.FromDateTime(localNow);
        var time = TimeOnly.FromDateTime(localNow);
        var availableSessions = db.WorkingSessions.Where(s =>
            (s.Date > today || s.Date == today && s.EndTime > time) &&
            s.Status == WorkingSessionStatus.Scheduled &&
            (s.BookingType == BookingType.FixedTimeSlot
                ? db.AppointmentSlots.Any(slot => slot.WorkingSessionId == s.Id && !slot.IsBlocked &&
                    (s.Date > today || slot.StartTime > time) &&
                    !db.Appointments.Any(a => a.AppointmentSlotId == slot.Id &&
                        !Appointment.ReleasedStatuses.Contains(a.Status)))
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
}
