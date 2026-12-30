using System.Security.Claims;
using Clinova.Application.DTOs;

namespace Clinova.Application.Interfaces;

// Cookie sessions for management users and token sessions for patients.
public interface ISignInService
{
    Task<bool> SignInManagementAsync(string email, string password);
    Task<bool> IsDoctorAwaitingApprovalAsync(string email);
    Task SignOutManagementAsync();

    Task<PatientSession?> SignInPatientAsync(string email, string password);
    Task<PatientSession?> RefreshPatientAsync(string refreshToken);
    Task SignOutPatientAsync(ClaimsPrincipal actor);
}
