using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Clinova.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Infrastructure.Identity;

// UserManager and these transactions must share one scoped context, so this takes
// ApplicationDbContext directly. Use it from a request scope, not a Blazor circuit.
public sealed class RegistrationService(
    UserManager<ApplicationUser> users, ApplicationDbContext db, TimeProvider clock) : IRegistrationService
{
    public async Task<AccountResult> RegisterPatientAsync(string email, string password, string firstName,
        string lastName, DateOnly dateOfBirth, Gender gender, CancellationToken cancellationToken)
    {
        if (dateOfBirth > ClinicTime.DateOf(clock.GetUtcNow()) || !Enum.IsDefined(gender))
            return new(false, ["Invalid patient profile."]);
        return await CreateAsync(NewUser(email, firstName, lastName), password, "Patient",
            user => db.Patients.Add(new Patient(user.Id, dateOfBirth, gender)), cancellationToken);
    }

    public async Task<AccountResult> RegisterDoctorAsync(string email, string password, string firstName,
        string lastName, int specialtyId, string qualifications, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(qualifications) ||
            !await db.Specialties.AnyAsync(s => s.Id == specialtyId && s.IsActive, cancellationToken))
            return new(false, ["Invalid doctor profile."]);
        return await CreateAsync(NewUser(email, firstName, lastName), password, "Doctor",
            user => db.Doctors.Add(new Doctor(user.Id, null, specialtyId, null, qualifications, 0, 0, 0, 0,
                DoctorVerificationStatus.Pending, null, null, null)), cancellationToken);
    }

    public async Task<AccountResult> CreateReceptionistAsync(ClaimsPrincipal actor, string email, string password,
        string firstName, string lastName, int clinicId, CancellationToken cancellationToken)
    {
        var admin = await users.RequireAdminAsync(actor);
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, cancellationToken))
            return new(false, ["Clinic is unavailable."]);
        return await CreateAsync(NewUser(email, firstName, lastName), password, "Receptionist", user =>
        {
            db.Receptionists.Add(new Receptionist(user.Id, clinicId));
            db.AuditLogs.Add(new AuditLog(admin.Id, "ReceptionistCreated", "Account", user.Id, null,
                clock.GetUtcNow()));
        }, cancellationToken);
    }

    private static ApplicationUser NewUser(string email, string firstName, string lastName) =>
        new() { UserName = email, Email = email, FirstName = firstName, LastName = lastName };

    // The account, its role and its profile are saved together or not at all.
    private async Task<AccountResult> CreateAsync(ApplicationUser user, string password, string role,
        Action<ApplicationUser> addProfile, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded) return result.ToAccountResult();
        result = await users.AddToRoleAsync(user, role);
        if (!result.Succeeded) return result.ToAccountResult();
        addProfile(user);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(true, []);
    }
}
