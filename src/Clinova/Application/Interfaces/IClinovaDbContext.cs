using System.Data;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinova.Application.Interfaces;

// Read models for account data owned by Identity, so use cases do not depend on it.
public sealed class UserAccount
{
    public string Id { get; init; } = "";
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string? Email { get; init; }
    public bool IsActive { get; init; }
    public string? ProfileImageReference { get; init; }
}

public sealed class UserRoleName
{
    public string UserId { get; init; } = "";
    public string NormalizedName { get; init; } = "";
}

public interface IClinovaDbContext : IAsyncDisposable
{
    DbSet<Patient> Patients { get; }
    DbSet<Doctor> Doctors { get; }
    DbSet<Receptionist> Receptionists { get; }
    DbSet<Clinic> Clinics { get; }
    DbSet<Specialty> Specialties { get; }
    DbSet<DoctorVerificationDocument> DoctorVerificationDocuments { get; }
    DbSet<ClinicWorkingHour> ClinicWorkingHours { get; }
    DbSet<DoctorSchedule> DoctorSchedules { get; }
    DbSet<ScheduleException> ScheduleExceptions { get; }
    DbSet<WorkingSession> WorkingSessions { get; }
    DbSet<AppointmentSlot> AppointmentSlots { get; }
    DbSet<Appointment> Appointments { get; }
    DbSet<MedicalRecord> MedicalRecords { get; }
    DbSet<MedicalRecordRevision> MedicalRecordRevisions { get; }
    DbSet<Prescription> Prescriptions { get; }
    DbSet<PrescriptionItem> PrescriptionItems { get; }
    DbSet<PrescriptionRevision> PrescriptionRevisions { get; }
    DbSet<Payment> Payments { get; }
    DbSet<DeviceToken> DeviceTokens { get; }
    DbSet<Review> Reviews { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<Conversation> Conversations { get; }
    DbSet<ChatMessage> ChatMessages { get; }
    IQueryable<UserAccount> UserAccounts { get; }
    IQueryable<UserRoleName> UserRoleNames { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolation, CancellationToken cancellationToken);

    // Serializes scheduling writes until the current transaction ends.
    Task AcquireSchedulingLockAsync(CancellationToken cancellationToken);

    // Returns the previous reference. The caller saves the change.
    Task<string?> SetProfileImageAsync(string userId, string reference, CancellationToken cancellationToken);
}

public interface IClinovaDbContextFactory
{
    Task<IClinovaDbContext> CreateAsync(CancellationToken cancellationToken);
}
