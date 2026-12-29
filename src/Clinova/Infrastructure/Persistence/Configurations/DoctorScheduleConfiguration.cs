using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class DoctorScheduleConfiguration : IEntityTypeConfiguration<DoctorSchedule>
{
    public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
    {
        builder.ToTable("DoctorSchedules", table =>
        {
            table.HasCheckConstraint("CK_DoctorSchedule_1", "[EndTime] > [StartTime]");
            table.HasCheckConstraint("CK_DoctorSchedule_2", "([BookingType] = 1 AND [SlotDurationMinutes] IS NOT NULL AND [SlotDurationMinutes] > 0 AND [MaxCapacity] IS NULL) OR ([BookingType] = 2 AND [MaxCapacity] IS NOT NULL AND [MaxCapacity] > 0 AND [SlotDurationMinutes] IS NULL)");
        });
        builder.HasKey(x => x.Id);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
    }
}
