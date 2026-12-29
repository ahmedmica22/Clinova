using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Domain.Enums;

namespace Clinova.Application.Interfaces;

// Creating accounts together with their patient, doctor or receptionist profile.
public interface IRegistrationService
{
    Task<AccountResult> RegisterPatientAsync(string email, string password, string firstName, string lastName,
        DateOnly dateOfBirth, Gender gender, CancellationToken cancellationToken);
    Task<AccountResult> RegisterDoctorAsync(string email, string password, string firstName, string lastName,
        int specialtyId, string qualifications, CancellationToken cancellationToken);
    Task<AccountResult> CreateReceptionistAsync(ClaimsPrincipal actor, string email, string password,
        string firstName, string lastName, int clinicId, CancellationToken cancellationToken);
}
