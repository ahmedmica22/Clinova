using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class AppointmentSlotConfiguration : IEntityTypeConfiguration<AppointmentSlot>
{
    public void Configure(EntityTypeBuilder<AppointmentSlot> builder)
    {
        builder.ToTable("AppointmentSlots", table =>
        {
            table.HasCheckConstraint("CK_AppointmentSlot_1", "[EndTime] > [StartTime]");
        });
        builder.HasKey(x => x.Id);
        builder.HasOne<WorkingSession>().WithMany().HasForeignKey(x => x.WorkingSessionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasAlternateKey(x => new { x.WorkingSessionId, x.Id });
        builder.HasIndex(x => new { x.WorkingSessionId, x.StartTime }).IsUnique();
    }
}
