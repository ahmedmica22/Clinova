using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class MedicalRecordRevisionConfiguration : IEntityTypeConfiguration<MedicalRecordRevision>
{
    public void Configure(EntityTypeBuilder<MedicalRecordRevision> builder)
    {
        builder.ToTable("MedicalRecordRevisions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ChangedByUserId).HasMaxLength(450);
        builder.HasOne<MedicalRecord>().WithMany().HasForeignKey(x => x.MedicalRecordId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.MedicalRecordId, x.VersionNumber }).IsUnique();
    }
}
