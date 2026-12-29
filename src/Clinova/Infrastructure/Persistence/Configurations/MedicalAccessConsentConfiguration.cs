using Clinova.Domain.Entities;
using Clinova.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinova.Infrastructure.Persistence.Configurations;

public sealed class MedicalAccessConsentConfiguration : IEntityTypeConfiguration<MedicalAccessConsent>
{
    public void Configure(EntityTypeBuilder<MedicalAccessConsent> builder)
    {
        builder.ToTable("MedicalAccessConsents");
        builder.HasKey(x => x.Id);
        builder.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
    }
}
