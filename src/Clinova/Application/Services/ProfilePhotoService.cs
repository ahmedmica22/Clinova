using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// The photo a doctor or a patient chooses for their own account.
public sealed class ProfilePhotoService(IClinovaDbContextFactory factory, IProtectedFileStore files)
{
    public async Task UploadAsync(ClaimsPrincipal actor, Stream content, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireUserAsync(actor, ct);
        if (!await db.HasRoleAsync(userId, Roles.Doctor, ct) && !await db.HasRoleAsync(userId, Roles.Patient, ct))
            throw new UnauthorizedAccessException();

        using var buffer = await ImageAndDocumentFiles.ReadLimitedAsync(content, UploadLimits.Photo, ct);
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

    // Null when the signed-in user has not chosen a photo.
    public async Task<(Stream Content, string ContentType)?> OpenOwnAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireUserAsync(actor, ct);
        var reference = await db.UserAccounts.Where(u => u.Id == userId).Select(u => u.ProfileImageReference)
            .SingleAsync(ct);
        return await OpenAsync(reference, ct);
    }

    // Administrators see the photo of a doctor they are still reviewing.
    public async Task<(Stream Content, string ContentType)?> OpenDoctorAsync(ClaimsPrincipal actor, int doctorId,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, Roles.Admin, ct);
        var reference = await (from doctor in db.Doctors
            join user in db.UserAccounts on doctor.UserId equals user.Id
            where doctor.Id == doctorId
            select user.ProfileImageReference).SingleOrDefaultAsync(ct);
        return await OpenAsync(reference, ct);
    }

    // Administrators see any account's photo in the users tables.
    public async Task<(Stream Content, string ContentType)?> OpenUserAsync(ClaimsPrincipal actor, string userId,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, Roles.Admin, ct);
        var reference = await db.UserAccounts.Where(u => u.Id == userId).Select(u => u.ProfileImageReference)
            .SingleOrDefaultAsync(ct);
        return await OpenAsync(reference, ct);
    }

    private async Task<(Stream Content, string ContentType)?> OpenAsync(string? reference, CancellationToken ct) =>
        reference is null
            ? null
            : (await files.OpenAsync(reference, ct), ImageAndDocumentFiles.ContentType(reference));
}
