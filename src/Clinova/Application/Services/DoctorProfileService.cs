using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// A doctor's own profile and verification request.
public sealed class DoctorProfileService(IClinovaDbContextFactory factory)
{
    public async Task SelectClinicAsync(ClaimsPrincipal actor, int clinicId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var id = await db.RequireRoleAsync(actor, "Doctor", ct);
        var doctor = await db.Doctors.SingleAsync(d => d.UserId == id, ct);
        if (doctor.VerificationStatus == DoctorVerificationStatus.Approved)
            throw new InvalidOperationException("An administrator must transfer approved doctors.");
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct)) throw new KeyNotFoundException();
        doctor.AssignClinic(clinicId);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateDoctorAsync(ClaimsPrincipal actor, DoctorDetails details, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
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
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
        var doctor = await db.Doctors.SingleAsync(d => d.UserId == userId, ct);
        if (doctor.VerificationStatus == DoctorVerificationStatus.Approved)
            throw new InvalidOperationException("Approved doctors do not need to resubmit.");
        if (!await db.DoctorVerificationDocuments.AnyAsync(d => d.DoctorId == doctor.Id, ct))
            throw new InvalidOperationException("A verification document is required.");
        doctor.SubmitForReview();
        await db.SaveChangesAsync(ct);
    }

    public async Task<OwnProfileView> OwnProfileAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
        var doctor = await db.Doctors.AsNoTracking().SingleAsync(d => d.UserId == userId, ct);
        var documents = await db.DoctorVerificationDocuments.AsNoTracking().Where(d => d.DoctorId == doctor.Id)
            .Select(d => new ReviewDocument(d.Id, d.DocumentType, d.UploadedAt)).ToListAsync(ct);
        return new(doctor.VerificationStatus, doctor.RejectionReason, doctor.ClinicId,
            new(doctor.SpecialtyId, doctor.Biography, doctor.Qualifications, doctor.YearsOfExperience,
                doctor.ConsultationFee, doctor.FollowUpFee, doctor.FollowUpValidDays), documents);
    }

    public async Task<DoctorReviewItem> GetOwnReviewAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
        var doctor = await db.Doctors.AsNoTracking().SingleAsync(d => d.UserId == userId, ct);
        var docs = await db.DoctorVerificationDocuments.AsNoTracking().Where(d => d.DoctorId == doctor.Id)
            .Select(d => new ReviewDocument(d.Id, d.DocumentType, d.UploadedAt)).ToListAsync(ct);
        return new(doctor.Id, "", doctor.VerificationStatus, doctor.ClinicId, doctor.Qualifications,
            doctor.RejectionReason, docs);
    }
}
