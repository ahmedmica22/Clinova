using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace Clinova.Infrastructure.Identity;

public sealed class SignInService(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    TokenService tokens,
    RefreshTokenStore refreshTokens) : ISignInService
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
        var user = await refreshTokens.RedeemAsync(refreshToken);
        return user is null ? null : await CreateSessionAsync(user);
    }

    public async Task SignOutPatientAsync(ClaimsPrincipal actor)
    {
        var user = await users.FindByIdAsync(actor.UserId() ?? "");
        if (user is not null) await refreshTokens.RevokeAsync(user);
    }

    private async Task<PatientSession?> CreateSessionAsync(ApplicationUser user)
    {
        var refreshToken = await refreshTokens.IssueAsync(user);
        return refreshToken is null ? null
            : new(tokens.CreateToken(user, await users.GetRolesAsync(user)), refreshToken);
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
