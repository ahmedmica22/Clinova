using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class DoctorVerificationDocumentConfiguration : IEntityTypeConfiguration<DoctorVerificationDocument>
{
    public void Configure(EntityTypeBuilder<DoctorVerificationDocument> builder)
    {
        builder.ToTable("DoctorVerificationDocuments");
        builder.HasKey(x => x.Id);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
    }
}
