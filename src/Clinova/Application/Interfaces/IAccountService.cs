using System.Security.Claims;
using Clinova.Application.DTOs;

namespace Clinova.Application.Interfaces;

// Changes to existing accounts.
public interface IAccountService
{
    Task<AccountProfile> GetProfileAsync(ClaimsPrincipal actor);
    Task<AccountResult> UpdateProfileAsync(ClaimsPrincipal actor, string firstName, string lastName);
    Task<AccountResult> ChangePasswordAsync(ClaimsPrincipal actor, string currentPassword, string newPassword);
    Task<bool> SetAccountActiveAsync(ClaimsPrincipal actor, string targetId, bool active);
}
