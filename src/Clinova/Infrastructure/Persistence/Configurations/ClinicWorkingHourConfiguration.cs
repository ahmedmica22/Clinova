using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class ClinicWorkingHourConfiguration : IEntityTypeConfiguration<ClinicWorkingHour>
{
    public void Configure(EntityTypeBuilder<ClinicWorkingHour> builder)
    {
        builder.ToTable("ClinicWorkingHours", table =>
        {
            table.HasCheckConstraint("CK_ClinicWorkingHour_1", "[ClosingTime] > [OpeningTime]");
        });
        builder.HasKey(x => x.Id);
        builder.HasOne<Clinic>().WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.NoAction);
    }
}
