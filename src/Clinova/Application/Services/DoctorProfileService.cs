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
        var doctor = await db.RequireDoctorProfileAsync(actor, ct);
        if (doctor.VerificationStatus == DoctorVerificationStatus.Approved)
            throw new InvalidOperationException("An administrator must transfer approved doctors.");
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct)) throw new KeyNotFoundException();
        doctor.AssignClinic(clinicId);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateDoctorAsync(ClaimsPrincipal actor, DoctorDetails details, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var doctor = await db.RequireDoctorProfileAsync(actor, ct);
        if (!await db.Specialties.AnyAsync(s => s.Id == details.SpecialtyId && s.IsActive, ct))
            throw new ArgumentException("Specialty is unavailable.");
        doctor.UpdateProfessionalDetails(details.SpecialtyId, details.Biography, details.Qualifications,
            details.YearsOfExperience, details.ConsultationFee, details.FollowUpFee, details.FollowUpValidDays);
        await db.SaveChangesAsync(ct);
    }

    public async Task SubmitReviewAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var doctor = await db.RequireDoctorProfileAsync(actor, ct);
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
        var doctor = await db.RequireDoctorProfileAsync(actor, ct);
        var documents = await DocumentsAsync(db, doctor.Id, ct);
        return new(doctor.VerificationStatus, doctor.RejectionReason, doctor.ClinicId,
            new(doctor.SpecialtyId, doctor.Biography, doctor.Qualifications, doctor.YearsOfExperience,
                doctor.ConsultationFee, doctor.FollowUpFee, doctor.FollowUpValidDays), documents);
    }

    public async Task<DoctorReviewItem> GetOwnReviewAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var doctor = await db.RequireDoctorProfileAsync(actor, ct);
        return new(doctor.Id, "", doctor.VerificationStatus, doctor.ClinicId, doctor.Qualifications,
            doctor.RejectionReason, await DocumentsAsync(db, doctor.Id, ct));
    }

    private static Task<List<ReviewDocument>> DocumentsAsync(IClinovaDbContext db, int doctorId,
        CancellationToken ct) =>
        db.DoctorVerificationDocuments.AsNoTracking().Where(d => d.DoctorId == doctorId)
            .Select(d => ImageAndDocumentFiles.ToReviewDocument(d)).ToListAsync(ct);
}
