using System.Security.Claims;
using Clinova.Domain.Enums;

namespace Clinova.Application.Interfaces;

public sealed record AccountResult(bool Succeeded, string[] Errors);
public sealed record PatientSession(string AccessToken, string RefreshToken);

// Account use cases. The implementation adapts ASP.NET Core Identity.
public interface IAccountService
{
    Task<AccountResult> RegisterPatientAsync(string email, string password, string firstName, string lastName,
        DateOnly dateOfBirth, Gender gender, CancellationToken cancellationToken);
    Task<AccountResult> RegisterDoctorAsync(string email, string password, string firstName, string lastName,
        int specialtyId, string qualifications, CancellationToken cancellationToken);
    Task<AccountResult> CreateReceptionistAsync(ClaimsPrincipal actor, string email, string password,
        string firstName, string lastName, int clinicId, CancellationToken cancellationToken);
    Task<bool> SetAccountActiveAsync(ClaimsPrincipal actor, string targetId, bool active);
    Task<AccountResult> UpdateProfileAsync(ClaimsPrincipal actor, string firstName, string lastName);
    Task<AccountResult> ChangePasswordAsync(ClaimsPrincipal actor, string currentPassword, string newPassword);

    Task<bool> SignInManagementAsync(string email, string password);
    Task SignOutManagementAsync();

    Task<PatientSession?> SignInPatientAsync(string email, string password);
    Task<PatientSession?> RefreshPatientAsync(string refreshToken);
    Task SignOutPatientAsync(ClaimsPrincipal actor);
}
