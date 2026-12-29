using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// A doctor's own profile, verification documents and photo.
public sealed class DoctorProfileService(
    IClinovaDbContextFactory factory, IProtectedFileStore documents, TimeProvider clock)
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

    public async Task UploadDocumentAsync(ClaimsPrincipal actor, VerificationDocumentType type,
        Stream content, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var id = await db.RequireRoleAsync(actor, "Doctor", ct);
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
            db.DoctorVerificationDocuments.Add(new DoctorVerificationDocument(doctor.Id, type, reference, clock.GetUtcNow()));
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
        try { await db.RequireRoleAsync(actor, "Admin", ct); admin = true; }
        catch (UnauthorizedAccessException) { }
        var userId = admin ? null : await db.RequireRoleAsync(actor, "Doctor", ct);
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

    public async Task UploadPhotoAsync(ClaimsPrincipal actor, Stream content, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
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
}
