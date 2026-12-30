using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Administrator review of doctors and their clinic assignment.
public sealed class DoctorApprovalService(IClinovaDbContextFactory factory, LiveAnnouncer live,
    TimeProvider clock)
{
    public async Task<IReadOnlyList<DoctorReviewItem>> GetReviewQueueAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, Roles.Admin, ct);
        var doctors = await (from doctor in db.Doctors.AsNoTracking()
            join user in db.UserAccounts on doctor.UserId equals user.Id
            where doctor.VerificationStatus == DoctorVerificationStatus.Pending ||
                  doctor.VerificationStatus == DoctorVerificationStatus.Rejected
            orderby doctor.Id
            select new { doctor.Id, user.Name, doctor.VerificationStatus,
                doctor.ClinicId, doctor.Qualifications, doctor.RejectionReason }).Take(100).ToListAsync(ct);
        var ids = doctors.Select(d => d.Id).ToArray();
        var documents = (await db.DoctorVerificationDocuments.AsNoTracking().Where(d => ids.Contains(d.DoctorId))
                .ToListAsync(ct))
            .ToLookup(d => d.DoctorId, ImageAndDocumentFiles.ToReviewDocument);
        return doctors.Select(d => new DoctorReviewItem(d.Id, d.Name, d.VerificationStatus, d.ClinicId,
            d.Qualifications, d.RejectionReason, documents[d.Id].ToList())).ToList();
    }

    public async Task<DoctorApplication> GetApplicationAsync(ClaimsPrincipal actor, int doctorId,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, Roles.Admin, ct);
        var doctor = await RequireDoctorAsync(db, doctorId, ct);
        var user = await db.UserAccounts.SingleAsync(u => u.Id == doctor.UserId, ct);
        var specialty = await db.Specialties.Where(s => s.Id == doctor.SpecialtyId).Select(s => s.Name)
            .SingleAsync(ct);
        var clinic = await db.Clinics.Where(c => c.Id == doctor.ClinicId).Select(c => c.Name).SingleOrDefaultAsync(ct);
        var documents = await db.DoctorVerificationDocuments.AsNoTracking().Where(d => d.DoctorId == doctorId)
            .OrderBy(d => d.UploadedAt).ToListAsync(ct);
        var review = new DoctorReviewItem(doctor.Id, $"{user.FirstName} {user.LastName}", doctor.VerificationStatus,
            doctor.ClinicId, doctor.Qualifications, doctor.RejectionReason,
            documents.Select(ImageAndDocumentFiles.ToReviewDocument).ToList());
        return new(review, user.Email, specialty, clinic, doctor.YearsOfExperience, doctor.Biography,
            doctor.ConsultationFee, doctor.FollowUpFee, doctor.FollowUpValidDays, user.ProfileImageReference != null);
    }

    public async Task ReviewDoctorAsync(ClaimsPrincipal actor, int doctorId, bool approved,
        int? clinicId, string? reason, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var reviewer = await db.RequireRoleAsync(actor, Roles.Admin, ct);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var doctor = await RequireDoctorAsync(db, doctorId, ct);
        if (approved) await EnsureCanBeApprovedAsync(db, doctor, clinicId, ct);
        await EnsureMayMoveAsync(db, doctor, clinicId, ct);
        doctor.Review(approved, clinicId, reason, reviewer, clock.GetUtcNow());
        var action = approved ? "DoctorApproved" : "DoctorRejected";
        db.Audit(reviewer, action, nameof(Doctor), doctor.Id, clock.GetUtcNow());
        NotifyDoctor(db, doctor, approved);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await live.NotificationAsync(doctor.UserId);
    }

    public async Task AssignClinicAsync(ClaimsPrincipal actor, int doctorId, int clinicId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, Roles.Admin, ct);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var doctor = await RequireDoctorAsync(db, doctorId, ct);
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct)) throw new KeyNotFoundException();
        if (doctor.VerificationStatus != DoctorVerificationStatus.Approved)
            throw new InvalidOperationException("Approve the doctor before transfer.");
        await EnsureMayMoveAsync(db, doctor, clinicId, ct);
        doctor.AssignClinic(clinicId);
        db.Audit(adminId, "DoctorTransferred", nameof(Doctor), doctor.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static async Task<Doctor> RequireDoctorAsync(IClinovaDbContext db, int id, CancellationToken ct) =>
        await db.Doctors.SingleOrDefaultAsync(d => d.Id == id, ct) ?? throw new KeyNotFoundException();

    private static async Task EnsureCanBeApprovedAsync(IClinovaDbContext db, Doctor doctor, int? clinicId,
        CancellationToken ct)
    {
        if (clinicId is null ||
            !await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct) ||
            !await db.DoctorVerificationDocuments.AnyAsync(d => d.DoctorId == doctor.Id, ct) ||
            !await db.UserAccounts.AnyAsync(u => u.Id == doctor.UserId && u.IsActive, ct))
            throw new InvalidOperationException(
                "Approval requires an active account, clinic and verification document.");
    }

    private async Task EnsureMayMoveAsync(IClinovaDbContext db, Doctor doctor, int? clinicId, CancellationToken ct)
    {
        if (doctor.ClinicId != clinicId &&
            await FutureBookings.AnyAsync(db, doctor.Id, null, clock.GetUtcNow(), ct))
            throw new InvalidOperationException("Resolve future bookings before transferring the doctor.");
    }

    private void NotifyDoctor(IClinovaDbContext db, Doctor doctor, bool approved) =>
        Notices.Add(db, doctor.UserId, null, NotificationType.DoctorVerificationUpdated, clock.GetUtcNow(), approved);
}
