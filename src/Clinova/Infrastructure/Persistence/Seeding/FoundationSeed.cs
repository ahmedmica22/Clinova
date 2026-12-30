using Clinova.Application.Common;
using Clinova.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Infrastructure.Persistence.Seeding;

internal static class FoundationSeed
{
    public static void Configure(ModelBuilder builder)
    {
        foreach (var role in new[] { Roles.Patient, Roles.Doctor, Roles.Receptionist, Roles.Admin })
        {
            builder.Entity<IdentityRole>().HasData(new
            {
                Id = $"clinova-role-{role.ToLowerInvariant()}",
                Name = role,
                NormalizedName = role.ToUpperInvariant(),
                ConcurrencyStamp = $"clinova-role-v1-{role.ToLowerInvariant()}"
            });
        }

        builder.Entity<Specialty>().HasData(
            new { Id = 1, Name = "General Practice", Description = "Synthetic sample specialty", IsActive = true },
            new { Id = 2, Name = "Dermatology", Description = "Synthetic sample specialty", IsActive = true });
        builder.Entity<Clinic>().HasData(new
        {
            Id = 1,
            Name = "Clinova Demo Clinic",
            Description = "Synthetic development clinic",
            Governorate = "Cairo",
            Area = "Demo Area",
            Address = "Demo address",
            PhoneNumber = "Demo contact",
            IsActive = true,
            CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
        });
    }
}
