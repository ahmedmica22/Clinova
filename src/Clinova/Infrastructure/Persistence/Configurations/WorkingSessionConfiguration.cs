using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class WorkingSessionConfiguration : IEntityTypeConfiguration<WorkingSession>
{
    public void Configure(EntityTypeBuilder<WorkingSession> builder)
    {
        builder.ToTable("WorkingSessions", table =>
        {
            table.HasCheckConstraint("CK_WorkingSession_1", "[EndTime] > [StartTime] AND [LastQueueNumber] >= 0");
            table.HasCheckConstraint("CK_WorkingSession_2", "([BookingType] = 1 AND [SlotDurationMinutes] IS NOT NULL AND [SlotDurationMinutes] > 0 AND [MaxCapacity] IS NULL) OR ([BookingType] = 2 AND [MaxCapacity] IS NOT NULL AND [MaxCapacity] > 0 AND [SlotDurationMinutes] IS NULL)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasOne<Doctor>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Clinic>().WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<DoctorSchedule>().WithMany().HasForeignKey(x => x.DoctorScheduleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.DoctorId, x.Date });
    }
}
