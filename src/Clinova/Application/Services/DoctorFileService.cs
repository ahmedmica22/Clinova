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
    private const int Megabyte = 1024 * 1024;

    public async Task UploadDocumentAsync(ClaimsPrincipal actor, VerificationDocumentType type,
        Stream content, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
        var doctor = await db.Doctors.SingleAsync(d => d.UserId == userId, ct);
        if (doctor.VerificationStatus == DoctorVerificationStatus.Approved || !Enum.IsDefined(type))
            throw new InvalidOperationException("Document submission is unavailable.");
        using var buffer = await ImageAndDocumentFiles.ReadLimitedAsync(content, 5 * Megabyte, ct);
        var extension = ImageAndDocumentFiles.IsPdf(buffer) ? ".pdf" :
            ImageAndDocumentFiles.ImageExtension(buffer)
            ?? throw new ArgumentException("Only PDF, PNG and JPEG documents are accepted.");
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
        var admin = await db.HasRoleAsync(userId, "Admin", ct);
        if (!admin) await db.RequireRoleAsync(actor, "Doctor", ct);
        var reference = await (from doc in db.DoctorVerificationDocuments
            join doctor in db.Doctors on doc.DoctorId equals doctor.Id
            where doc.Id == documentId && (admin || doctor.UserId == userId)
            select doc.FileUrl).SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
        return (await files.OpenAsync(reference, ct), ImageAndDocumentFiles.ContentType(reference));
    }

    public async Task UploadPhotoAsync(ClaimsPrincipal actor, Stream content, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
        using var buffer = await ImageAndDocumentFiles.ReadLimitedAsync(content, 2 * Megabyte, ct);
        var extension = ImageAndDocumentFiles.ImageExtension(buffer)
            ?? throw new ArgumentException("Only PNG and JPEG photos are accepted.");
        var reference = await files.SaveAsync(buffer, extension, ct);
        string? previous;
        try
        {
            previous = await db.SetProfileImageAsync(userId, reference, ct);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await files.DeleteAsync(reference);
            throw;
        }
        if (previous is not null) await files.DeleteAsync(previous);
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
