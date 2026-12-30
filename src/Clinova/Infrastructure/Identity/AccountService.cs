using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Clinova.Infrastructure.Identity;

// Shares one scoped context with UserManager. Use it from a request scope.
public sealed class AccountService(
    UserManager<ApplicationUser> users, ApplicationDbContext db, TimeProvider clock) : IAccountService
{
    public async Task<AccountProfile> GetProfileAsync(ClaimsPrincipal actor)
    {
        var user = await users.RequireActiveUserAsync(actor);
        return new(user.FirstName, user.LastName, user.Email, user.ProfileImageUrl is not null);
    }

    public async Task<AccountResult> UpdateProfileAsync(ClaimsPrincipal actor, string firstName, string lastName)
    {
        var user = await users.RequireActiveUserAsync(actor);
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) ||
            firstName.Length > 200 || lastName.Length > 200)
            return new(false, ["Invalid name."]);
        user.FirstName = firstName;
        user.LastName = lastName;
        return (await users.UpdateAsync(user)).ToAccountResult();
    }

    public async Task<AccountResult> ChangePasswordAsync(ClaimsPrincipal actor, string currentPassword,
        string newPassword)
    {
        var user = await users.RequireActiveUserAsync(actor);
        return (await users.ChangePasswordAsync(user, currentPassword, newPassword)).ToAccountResult();
    }

    // Rotating the security stamp ends the account's existing sessions and tokens.
    public async Task<bool> SetAccountActiveAsync(ClaimsPrincipal actor, string targetId, bool active)
    {
        var admin = await users.RequireAdminAsync(actor);
        var target = await users.FindByIdAsync(targetId);
        if (target is null) return false;
        target.IsActive = active;
        db.AuditLogs.Add(new AuditLog(admin.Id, active ? "AccountActivated" : "AccountSuspended",
            "Account", target.Id, null, clock.GetUtcNow()));
        return (await users.UpdateSecurityStampAsync(target)).Succeeded;
    }
}
