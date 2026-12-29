using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Clinova.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Infrastructure.Identity;


// Identity adapter. UserManager and these transactions must share one scoped context,
// so this service takes ApplicationDbContext directly. Call it from a request scope,
// not from a long-lived Blazor circuit.
public sealed class AccountService(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    ApplicationDbContext db,
    TokenService tokens,
    TimeProvider clock) : IAccountService
{
    private static readonly string[] ManagementRoles = ["Doctor", "Receptionist", "Admin"];

    public async Task<bool> SignInManagementAsync(string email, string password)
    {
        var user = await ValidatePasswordAsync(email, password, ManagementRoles);
        if (user is null) return false;
        await signIn.SignInAsync(user, isPersistent: false);
        return true;
    }

    public Task SignOutManagementAsync() => signIn.SignOutAsync();

    public async Task<PatientSession?> SignInPatientAsync(string email, string password)
    {
        var user = await ValidatePasswordAsync(email, password, ["Patient"]);
        return user is null ? null : await CreateSessionAsync(user);
    }

    public async Task<PatientSession?> RefreshPatientAsync(string refreshToken)
    {
        var user = await RedeemRefreshTokenAsync(refreshToken);
        return user is null ? null : await CreateSessionAsync(user);
    }

    public async Task SignOutPatientAsync(ClaimsPrincipal actor)
    {
        var user = await users.FindByIdAsync(actor.UserId() ?? "");
        if (user is not null) await users.RemoveAuthenticationTokenAsync(user, TokenProvider, RefreshName);
    }

    public async Task<AccountResult> ChangePasswordAsync(ClaimsPrincipal actor, string currentPassword, string newPassword)
    {
        var user = await RequireActiveUserAsync(actor);
        return ToResult(await users.ChangePasswordAsync(user, currentPassword, newPassword));
    }

    public async Task<AccountResult> UpdateProfileAsync(
        ClaimsPrincipal actor, string firstName, string lastName)
    {
        var user = await RequireActiveUserAsync(actor);
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) ||
            firstName.Length > 200 || lastName.Length > 200)
            return new(false, ["Invalid name."]);
        user.FirstName = firstName;
        user.LastName = lastName;
        return ToResult(await users.UpdateAsync(user));
    }

    public async Task<AccountResult> RegisterDoctorAsync(
        string email, string password, string firstName, string lastName,
        int specialtyId, string qualifications, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(qualifications) ||
            !await db.Specialties.AnyAsync(s => s.Id == specialtyId && s.IsActive, cancellationToken))
            return new(false, ["Invalid doctor profile."]);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new ApplicationUser { UserName = email, Email = email, FirstName = firstName, LastName = lastName };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded) return ToResult(result);
        result = await users.AddToRoleAsync(user, "Doctor");
        if (!result.Succeeded) return ToResult(result);
        db.Doctors.Add(new Doctor(user.Id, null, specialtyId, null, qualifications, 0, 0, 0, 0,
            DoctorVerificationStatus.Pending, null, null, null));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(true, []);
    }

    public async Task<bool> SetAccountActiveAsync(
        ClaimsPrincipal actor, string targetId, bool active)
    {
        var admin = await RequireAdminAsync(actor);
        var target = await users.FindByIdAsync(targetId);
        if (target is null) return false;
        target.IsActive = active;
        db.AuditLogs.Add(new AuditLog(admin.Id, active ? "AccountActivated" : "AccountSuspended",
            "Account", target.Id, null, clock.GetUtcNow()));
        var result = await users.UpdateSecurityStampAsync(target);
        return result.Succeeded;
    }

    // One refresh session per patient: a new sign-in replaces the previous one.
    private const string TokenProvider = "Clinova";
    private const string RefreshName = "RefreshToken";
    private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(30);

    private async Task<string?> IssueRefreshTokenAsync(ApplicationUser user)
    {
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expires = clock.GetUtcNow().Add(RefreshLifetime).ToUnixTimeSeconds();
        var result = await users.SetAuthenticationTokenAsync(user, TokenProvider, RefreshName,
            $"{Hash(secret)}|{expires}|{user.SecurityStamp}");
        return result.Succeeded ? $"{user.Id}.{secret}" : null;
    }

    private async Task<ApplicationUser?> RedeemRefreshTokenAsync(string refreshToken)
    {
        var parts = refreshToken.Split('.');
        if (parts.Length != 2) return null;
        var user = await users.FindByIdAsync(parts[0]);
        if (user is null || !user.IsActive || !await users.IsInRoleAsync(user, "Patient")) return null;
        var stored = (await users.GetAuthenticationTokenAsync(user, TokenProvider, RefreshName))?.Split('|');
        // A password change or suspension rotates the security stamp and ends the session.
        if (stored is not { Length: 3 } ||
            !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(stored[0]), Encoding.ASCII.GetBytes(Hash(parts[1]))) ||
            !long.TryParse(stored[1], out var expires) || expires < clock.GetUtcNow().ToUnixTimeSeconds() ||
            stored[2] != user.SecurityStamp) return null;
        return user;
    }

    // Replacing the stored token retires the previous one. The user's concurrency
    // stamp makes a simultaneous second use fail.
    private async Task<PatientSession?> CreateSessionAsync(ApplicationUser user)
    {
        var refreshToken = await IssueRefreshTokenAsync(user);
        return refreshToken is null ? null
            : new(tokens.CreateToken(user, await users.GetRolesAsync(user)), refreshToken);
    }

    private async Task<ApplicationUser> RequireActiveUserAsync(ClaimsPrincipal actor)
    {
        var id = actor.UserId();
        var user = id is null ? null : await users.FindByIdAsync(id);
        return user is { IsActive: true } ? user : throw new UnauthorizedAccessException();
    }

    private async Task<ApplicationUser> RequireAdminAsync(ClaimsPrincipal actor)
    {
        var user = await RequireActiveUserAsync(actor);
        return await users.IsInRoleAsync(user, "Admin") ? user : throw new UnauthorizedAccessException();
    }

    private static AccountResult ToResult(IdentityResult result) =>
        new(result.Succeeded, result.Errors.Select(e => e.Description).ToArray());

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public async Task<AccountResult> CreateReceptionistAsync(
        ClaimsPrincipal actor, string email, string password, string firstName, string lastName,
        int clinicId, CancellationToken cancellationToken)
    {
        var admin = await RequireAdminAsync(actor);
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, cancellationToken))
            return new(false, ["Clinic is unavailable."]);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new ApplicationUser { UserName = email, Email = email, FirstName = firstName, LastName = lastName };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded) return ToResult(result);
        result = await users.AddToRoleAsync(user, "Receptionist");
        if (!result.Succeeded) return ToResult(result);
        db.Receptionists.Add(new Receptionist(user.Id, clinicId));
        db.AuditLogs.Add(new AuditLog(admin.Id, "ReceptionistCreated", "Account", user.Id, null, clock.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(true, []);
    }

    public async Task<AccountResult> RegisterPatientAsync(
        string email, string password, string firstName, string lastName,
        DateOnly dateOfBirth, Gender gender, CancellationToken cancellationToken)
    {
        if (dateOfBirth > ClinicTime.DateOf(clock.GetUtcNow()) || !Enum.IsDefined(gender))
            return new(false, ["Invalid patient profile."]);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new ApplicationUser { UserName = email, Email = email, FirstName = firstName, LastName = lastName };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            return ToResult(result);
        result = await users.AddToRoleAsync(user, "Patient");
        if (!result.Succeeded)
            return ToResult(result);

        db.Patients.Add(new Patient(user.Id, dateOfBirth, gender));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(true, []);
    }

    private async Task<ApplicationUser?> ValidatePasswordAsync(string email, string password, string[] allowedRoles)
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

}
