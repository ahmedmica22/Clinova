using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Microsoft.AspNetCore.Identity;

namespace Clinova.Infrastructure.Identity;

internal static class IdentityExtensions
{
    public static async Task<ApplicationUser> RequireActiveUserAsync(this UserManager<ApplicationUser> users,
        ClaimsPrincipal actor)
    {
        var id = actor.UserId();
        var user = id is null ? null : await users.FindByIdAsync(id);
        return user is { IsActive: true } ? user : throw new UnauthorizedAccessException();
    }

    public static async Task<ApplicationUser> RequireAdminAsync(this UserManager<ApplicationUser> users,
        ClaimsPrincipal actor)
    {
        var user = await users.RequireActiveUserAsync(actor);
        return await users.IsInRoleAsync(user, Roles.Admin) ? user : throw new UnauthorizedAccessException();
    }

    public static AccountResult ToAccountResult(this IdentityResult result) =>
        new(result.Succeeded, result.Errors.Select(e => e.Description).ToArray());
}
