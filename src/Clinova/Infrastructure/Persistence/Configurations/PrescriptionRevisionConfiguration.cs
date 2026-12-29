using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class PrescriptionRevisionConfiguration : IEntityTypeConfiguration<PrescriptionRevision>
{
    public void Configure(EntityTypeBuilder<PrescriptionRevision> builder)
    {
        builder.ToTable("PrescriptionRevisions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ChangedByUserId).HasMaxLength(450);
        builder.HasOne<Prescription>().WithMany().HasForeignKey(x => x.PrescriptionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.PrescriptionId, x.VersionNumber }).IsUnique();
    }
}
