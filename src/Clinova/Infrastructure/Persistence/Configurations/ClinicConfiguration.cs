using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class ClinicConfiguration : IEntityTypeConfiguration<Clinic>
{
    public void Configure(EntityTypeBuilder<Clinic> builder)
    {
        builder.ToTable("Clinics");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(450);
        builder.Property(x => x.Governorate).HasMaxLength(200);
        builder.Property(x => x.Area).HasMaxLength(200);
        builder.Property(x => x.Address).HasMaxLength(450);
        builder.Property(x => x.PhoneNumber).HasMaxLength(450);
        builder.HasIndex(x => new { x.Governorate, x.Area });
    }
}
