using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Clinova.Infrastructure.Persistence;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Infrastructure.Identity;

public sealed record RegistrationResult(bool Succeeded, string[] Errors);

// Identity adapter. UserManager and these transactions must share one scoped context,
// so this service takes ApplicationDbContext directly. Call it from a request scope,
// not from a long-lived Blazor circuit.
public sealed class AccountService(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    ApplicationDbContext db)
{
    public async Task<RegistrationResult> UpdateProfileAsync(
        ClaimsPrincipal actor, string firstName, string lastName)
    {
        if (actor.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException();
        var id = actor.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? actor.FindFirst("sub")?.Value;
        var user = id is null ? null : await users.FindByIdAsync(id);
        if (user is null || !user.IsActive) throw new UnauthorizedAccessException();
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) ||
            firstName.Length > 200 || lastName.Length > 200)
            return new(false, ["Invalid name."]);
        user.FirstName = firstName;
        user.LastName = lastName;
        var result = await users.UpdateAsync(user);
        return new(result.Succeeded, result.Errors.Select(e => e.Description).ToArray());
    }

    public async Task<RegistrationResult> RegisterDoctorAsync(
        string email, string password, string firstName, string lastName,
        int specialtyId, string qualifications, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(qualifications) ||
            !await db.Specialties.AnyAsync(s => s.Id == specialtyId && s.IsActive, cancellationToken))
            return new(false, ["Invalid doctor profile."]);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new ApplicationUser { UserName = email, Email = email, FirstName = firstName, LastName = lastName };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded) return new(false, result.Errors.Select(e => e.Description).ToArray());
        result = await users.AddToRoleAsync(user, "Doctor");
        if (!result.Succeeded) return new(false, result.Errors.Select(e => e.Description).ToArray());
        db.Doctors.Add(new Doctor(user.Id, null, specialtyId, null, qualifications, 0, 0, 0, 0,
            DoctorVerificationStatus.Pending, null, null, null));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(true, []);
    }

    public async Task<bool> SetAccountActiveAsync(
        ClaimsPrincipal actor, string targetId, bool active)
    {
        var admin = actor.Identity?.IsAuthenticated == true ? await users.GetUserAsync(actor) : null;
        if (admin is null || !admin.IsActive || !await users.IsInRoleAsync(admin, "Admin"))
            throw new UnauthorizedAccessException();
        var target = await users.FindByIdAsync(targetId);
        if (target is null) return false;
        target.IsActive = active;
        db.AuditLogs.Add(new AuditLog(admin.Id, active ? "AccountActivated" : "AccountSuspended",
            "Account", target.Id, null, DateTimeOffset.UtcNow));
        var result = await users.UpdateSecurityStampAsync(target);
        return result.Succeeded;
    }

    // One refresh session per patient: a new sign-in replaces the previous one.
    private const string TokenProvider = "Clinova";
    private const string RefreshName = "RefreshToken";
    private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(30);

    public async Task<string?> IssueRefreshTokenAsync(ApplicationUser user)
    {
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expires = DateTimeOffset.UtcNow.Add(RefreshLifetime).ToUnixTimeSeconds();
        var result = await users.SetAuthenticationTokenAsync(user, TokenProvider, RefreshName,
            $"{Hash(secret)}|{expires}|{user.SecurityStamp}");
        return result.Succeeded ? $"{user.Id}.{secret}" : null;
    }

    public async Task<(ApplicationUser User, string RefreshToken)?> RotateRefreshTokenAsync(string refreshToken)
    {
        var parts = refreshToken.Split('.');
        if (parts.Length != 2) return null;
        var user = await users.FindByIdAsync(parts[0]);
        if (user is null || !user.IsActive || !await users.IsInRoleAsync(user, "Patient")) return null;
        var stored = (await users.GetAuthenticationTokenAsync(user, TokenProvider, RefreshName))?.Split('|');
        // A password change or suspension rotates the security stamp and ends the session.
        if (stored is not { Length: 3 } ||
            !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(stored[0]), Encoding.ASCII.GetBytes(Hash(parts[1]))) ||
            !long.TryParse(stored[1], out var expires) || expires < DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
            stored[2] != user.SecurityStamp) return null;
        // The user's concurrency stamp makes a simultaneous second use fail.
        var next = await IssueRefreshTokenAsync(user);
        return next is null ? null : (user, next);
    }

    public async Task RevokeRefreshTokenAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is not null) await users.RemoveAuthenticationTokenAsync(user, TokenProvider, RefreshName);
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public async Task<RegistrationResult> CreateReceptionistAsync(
        ClaimsPrincipal actor, string email, string password, string firstName, string lastName,
        int clinicId, CancellationToken cancellationToken)
    {
        var admin = actor.Identity?.IsAuthenticated == true ? await users.GetUserAsync(actor) : null;
        if (admin is null || !admin.IsActive || !await users.IsInRoleAsync(admin, "Admin"))
            throw new UnauthorizedAccessException();
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, cancellationToken))
            return new(false, ["Clinic is unavailable."]);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new ApplicationUser { UserName = email, Email = email, FirstName = firstName, LastName = lastName };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded) return new(false, result.Errors.Select(e => e.Description).ToArray());
        result = await users.AddToRoleAsync(user, "Receptionist");
        if (!result.Succeeded) return new(false, result.Errors.Select(e => e.Description).ToArray());
        db.Receptionists.Add(new Receptionist(user.Id, clinicId));
        db.AuditLogs.Add(new AuditLog(admin.Id, "ReceptionistCreated", "Account", user.Id, null, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(true, []);
    }

    public async Task<RegistrationResult> RegisterPatientAsync(
        string email, string password, string firstName, string lastName,
        DateOnly dateOfBirth, Gender gender, CancellationToken cancellationToken)
    {
        if (dateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow) || !Enum.IsDefined(gender))
            return new(false, ["Invalid patient profile."]);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new ApplicationUser { UserName = email, Email = email, FirstName = firstName, LastName = lastName };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            return new(false, result.Errors.Select(e => e.Description).ToArray());
        result = await users.AddToRoleAsync(user, "Patient");
        if (!result.Succeeded)
            return new(false, result.Errors.Select(e => e.Description).ToArray());

        db.Patients.Add(new Patient(user.Id, dateOfBirth, gender));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(true, []);
    }

    public async Task<ApplicationUser?> ValidatePasswordAsync(string email, string password, string[] allowedRoles)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null || !user.IsActive || await users.GetTwoFactorEnabledAsync(user))
            return null;
        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!result.Succeeded)
            return null;
        var roles = await users.GetRolesAsync(user);
        return roles.Any(role => allowedRoles.Contains(role, StringComparer.Ordinal)) ? user : null;
    }

    public Task<IList<string>> GetRolesAsync(ApplicationUser user) => users.GetRolesAsync(user);
}
