using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// A doctor's verification documents and public photo.
public sealed class DoctorFileService(
    IClinovaDbContextFactory factory, IProtectedFileStore files, TimeProvider clock)
{
    public async Task UploadDocumentAsync(ClaimsPrincipal actor, VerificationDocumentType type,
        Stream content, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var doctor = await db.RequireDoctorProfileAsync(actor, ct);
        if (doctor.VerificationStatus == DoctorVerificationStatus.Approved || !Enum.IsDefined(type))
            throw new InvalidOperationException("Document submission is unavailable.");
        using var buffer = await ImageAndDocumentFiles.ReadLimitedAsync(content, UploadLimits.Document, ct);
        var extension = ImageAndDocumentFiles.DocumentExtension(buffer);
        var reference = await files.SaveAsync(buffer, extension, ct);
        try
        {
            db.DoctorVerificationDocuments.Add(
                new DoctorVerificationDocument(doctor.Id, type, reference, clock.GetUtcNow()));
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await files.DeleteAsync(reference);
            throw;
        }
    }

    // Administrators may read any document; a doctor only their own.
    public async Task<(Stream Content, string ContentType)> OpenDocumentAsync(
        ClaimsPrincipal actor, int documentId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireUserAsync(actor, ct);
        var admin = await db.HasRoleAsync(userId, Roles.Admin, ct);
        if (!admin) await db.RequireRoleAsync(actor, Roles.Doctor, ct);
        var reference = await (from doc in db.DoctorVerificationDocuments
            join doctor in db.Doctors on doc.DoctorId equals doctor.Id
            where doc.Id == documentId && (admin || doctor.UserId == userId)
            select doc.FileUrl).SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
        return (await files.OpenAsync(reference, ct), ImageAndDocumentFiles.ContentType(reference));
    }

    // Only approved, active doctors have a public photo.
    public async Task<(Stream Content, string ContentType)> OpenPhotoAsync(int doctorId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var reference = await (from doctor in db.Doctors
            join user in db.UserAccounts on doctor.UserId equals user.Id
            where doctor.Id == doctorId && user.IsActive &&
                  doctor.VerificationStatus == DoctorVerificationStatus.Approved
            select user.ProfileImageReference).SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
        return (await files.OpenAsync(reference, ct), ImageAndDocumentFiles.ContentType(reference));
    }
}
