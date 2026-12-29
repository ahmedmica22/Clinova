using System.Data;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinova.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IClinovaDbContext
{
    public IQueryable<UserAccount> UserAccounts => Users.Select(u => new UserAccount
    {
        Id = u.Id, FirstName = u.FirstName, LastName = u.LastName, Email = u.Email,
        IsActive = u.IsActive, ProfileImageReference = u.ProfileImageUrl
    });

    public IQueryable<UserRoleName> UserRoleNames =>
        from membership in UserRoles
        join role in Roles on membership.RoleId equals role.Id
        select new UserRoleName { UserId = membership.UserId, NormalizedName = role.NormalizedName! };

    public Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolation,
        CancellationToken cancellationToken) =>
        Database.BeginTransactionAsync(isolation, cancellationToken);

    public Task AcquireSchedulingLockAsync(CancellationToken cancellationToken) =>
        Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'Clinova.Scheduling',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 51000, 'Scheduling lock unavailable.', 1;
            """, cancellationToken);

    public async Task<string?> SetProfileImageAsync(string userId, string reference,
        CancellationToken cancellationToken)
    {
        var user = await Users.SingleAsync(u => u.Id == userId, cancellationToken);
        var previous = user.ProfileImageUrl;
        user.ProfileImageUrl = reference;
        return previous;
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Receptionist> Receptionists => Set<Receptionist>();
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<DoctorVerificationDocument> DoctorVerificationDocuments => Set<DoctorVerificationDocument>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<ScheduleException> ScheduleExceptions => Set<ScheduleException>();
    public DbSet<WorkingSession> WorkingSessions => Set<WorkingSession>();
    public DbSet<AppointmentSlot> AppointmentSlots => Set<AppointmentSlot>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<MedicalAccessConsent> MedicalAccessConsents => Set<MedicalAccessConsent>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<MedicalRecordRevision> MedicalRecordRevisions => Set<MedicalRecordRevision>();
    public DbSet<PrescriptionRevision> PrescriptionRevisions => Set<PrescriptionRevision>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        Seeding.FoundationSeed.Configure(builder);
    }
}
