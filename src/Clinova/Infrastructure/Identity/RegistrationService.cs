using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Application.Common;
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
    UserManager<ApplicationUser> users, ApplicationDbContext db, TimeProvider clock,
    IProtectedFileStore files) : IRegistrationService
{
    public async Task<AccountResult> RegisterPatientAsync(string email, string password, string firstName,
        string lastName, DateOnly dateOfBirth, Gender gender, CancellationToken cancellationToken)
    {
        if (dateOfBirth > ClinicTime.DateOf(clock.GetUtcNow()) || !Enum.IsDefined(gender))
            return new(false, ["Invalid patient profile."]);
        return await CreateAsync(NewUser(email, firstName, lastName), password, Roles.Patient,
            user => db.Patients.Add(new Patient(user.Id, dateOfBirth, gender)), cancellationToken);
    }

    public async Task<AccountResult> RegisterDoctorAsync(string email, string password, string firstName,
        string lastName, int specialtyId, string qualifications, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(qualifications) ||
            !await db.Specialties.AnyAsync(s => s.Id == specialtyId && s.IsActive, cancellationToken))
            return new(false, ["Invalid doctor profile."]);
        return await CreateAsync(NewUser(email, firstName, lastName), password, Roles.Doctor,
            user => db.Doctors.Add(new Doctor(user.Id, null, specialtyId, null, qualifications, 0, 0, 0, 0,
                DoctorVerificationStatus.Pending, null, null, null)), cancellationToken);
    }

    public async Task<AccountResult> RegisterDoctorWithDocumentsAsync(string email, string password, string firstName,
        string lastName, int specialtyId, Stream medicalLicense, Stream qualificationCertificate, CancellationToken ct)
    {
        if (!await db.Specialties.AnyAsync(s => s.Id == specialtyId && s.IsActive, ct))
            return new(false, ["Invalid specialty."]);
        using var license =
            await ImageAndDocumentFiles.ReadLimitedAsync(medicalLicense, UploadLimits.Document, ct);
        using var certificate =
            await ImageAndDocumentFiles.ReadLimitedAsync(qualificationCertificate, UploadLimits.Document, ct);
        var licenseExtension = ImageAndDocumentFiles.DocumentExtension(license);
        var certificateExtension = ImageAndDocumentFiles.DocumentExtension(certificate);
        var references = new List<string>();
        var committed = false;
        try
        {
            references.Add(await files.SaveAsync(license, licenseExtension, ct));
            references.Add(await files.SaveAsync(certificate, certificateExtension, ct));
            var result = await CreateAsync(NewUser(email, firstName, lastName), password, Roles.Doctor,
                user => db.Doctors.Add(new Doctor(user.Id, null, specialtyId, null, "", 0, 0, 0, 0,
                    DoctorVerificationStatus.Pending, null, null, null)), ct, async user =>
                {
                    var doctorId = await db.Doctors.Where(d => d.UserId == user.Id).Select(d => d.Id).SingleAsync(ct);
                    var uploadedAt = clock.GetUtcNow();
                    db.DoctorVerificationDocuments.AddRange(
                        new DoctorVerificationDocument(
                            doctorId, VerificationDocumentType.MedicalSyndicateCard, references[0], uploadedAt),
                        new DoctorVerificationDocument(
                            doctorId, VerificationDocumentType.QualificationCertificate, references[1], uploadedAt));
                });
            committed = result.Succeeded;
            return result;
        }
        finally
        {
            if (!committed)
                foreach (var reference in references) await files.DeleteAsync(reference);
        }
    }

    public async Task<AccountResult> CreateReceptionistAsync(ClaimsPrincipal actor, string email, string password,
        string firstName, string lastName, int clinicId, CancellationToken cancellationToken)
    {
        var admin = await users.RequireAdminAsync(actor);
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, cancellationToken))
            return new(false, ["Clinic is unavailable."]);
        return await CreateAsync(NewUser(email, firstName, lastName), password, Roles.Receptionist, user =>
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
        Action<ApplicationUser> addProfile, CancellationToken cancellationToken,
        Func<ApplicationUser, Task>? addDocuments = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded) return result.ToAccountResult();
        result = await users.AddToRoleAsync(user, role);
        if (!result.Succeeded) return result.ToAccountResult();
        addProfile(user);
        await db.SaveChangesAsync(cancellationToken);
        if (addDocuments is not null)
        {
            await addDocuments(user);
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return new(true, []);
    }
}
