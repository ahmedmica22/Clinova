using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments", table =>
        {
            table.HasCheckConstraint("CK_Appointment_1", "[ConsultationFee] >= 0");
            table.HasCheckConstraint("CK_Appointment_2", "([AppointmentSlotId] IS NOT NULL AND [QueueNumber] IS NULL) OR ([AppointmentSlotId] IS NULL AND [QueueNumber] IS NOT NULL AND [QueueNumber] > 0)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ConsultationFee).HasPrecision(18, 2);
        builder.Property(x => x.CreatedByUserId).HasMaxLength(450);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(200);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<WorkingSession>().WithMany().HasForeignKey(x => x.WorkingSessionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Appointment>().WithMany().HasForeignKey(x => x.PreviousAppointmentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.PatientId, x.Status });
        builder.HasIndex(x => new { x.WorkingSessionId, x.Status });
        builder.HasOne<AppointmentSlot>().WithMany().HasForeignKey(x => new { x.WorkingSessionId, x.AppointmentSlotId })
            .HasPrincipalKey(x => new { x.WorkingSessionId, x.Id })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => x.AppointmentSlotId).IsUnique()
            .HasFilter("[AppointmentSlotId] IS NOT NULL AND [Status] IN (1, 2, 3, 4)");
        builder.HasIndex(x => new { x.WorkingSessionId, x.QueueNumber }).IsUnique().HasFilter("[QueueNumber] IS NOT NULL");
        builder.HasIndex(x => new { x.CreatedByUserId, x.IdempotencyKey }).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
    }
}
