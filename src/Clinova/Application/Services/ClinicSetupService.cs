using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Administrator setup of clinics, their working hours and specialties.
public sealed class ClinicSetupService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    public async Task<AdminCatalogView> GetAdminCatalogAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, "Admin", ct);
        var clinics = await db.Clinics.AsNoTracking().OrderBy(c => c.Name).Select(c => new AdminClinicView(
            c.Id, c.Name, c.Description, c.Governorate, c.Area, c.Address, c.PhoneNumber, c.IsActive,
            db.ClinicWorkingHours.Where(h => h.ClinicId == c.Id)
                .Select(h => new WorkingHoursView(h.DayOfWeek, h.OpeningTime, h.ClosingTime)).ToList()))
            .ToListAsync(ct);
        var specialties = await db.Specialties.AsNoTracking().OrderBy(s => s.Name)
            .Select(s => new AdminSpecialtyView(s.Id, s.Name, s.Description, s.IsActive)).ToListAsync(ct);
        var receptionists = await (from r in db.Receptionists.AsNoTracking()
            join u in db.UserAccounts on r.UserId equals u.Id
            select new AdminReceptionistView(r.Id, r.ClinicId, u.FirstName + " " + u.LastName)).ToListAsync(ct);
        return new(clinics, specialties, receptionists);
    }

    // A null id creates the clinic.
    public async Task<int> SaveClinicAsync(ClaimsPrincipal actor, int? id, ClinicDetails details, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
        Validate(details);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var clinic = id is null ? Add(db, details) : await UpdateAsync(db, id.Value, details, ct);
        await db.SaveChangesAsync(ct);
        db.Audit(adminId, id is null ? "ClinicCreated" : "ClinicUpdated", nameof(Clinic), clinic.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return clinic.Id;
    }

    // A null id creates the specialty.
    public async Task<int> SaveSpecialtyAsync(ClaimsPrincipal actor, int? id, string name,
        string? description, bool active, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
        if (string.IsNullOrWhiteSpace(name) || name.Length > TextRules.ShortText)
            throw new ArgumentException("Invalid specialty name.");
        var specialty = id is null ? new Specialty(name, description, active) :
            await db.Specialties.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw new KeyNotFoundException();
        if (await db.Specialties.AnyAsync(s => s.Name == name && s.Id != (id ?? 0), ct))
            throw new InvalidOperationException("Specialty already exists.");
        specialty.Update(name, description, active);
        if (id is null) db.Specialties.Add(specialty);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.SaveChangesAsync(ct);
        var action = id is null ? "SpecialtyCreated" : "SpecialtyUpdated";
        db.Audit(adminId, action, nameof(Specialty), specialty.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return specialty.Id;
    }

    public async Task SetWorkingHoursAsync(ClaimsPrincipal actor, int clinicId,
        IReadOnlyList<WorkingHoursInput> hours, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
        Validate(hours);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId, ct)) throw new KeyNotFoundException();
        if (await FutureBookings.AnyAsync(db, null, clinicId, clock.GetUtcNow(), ct))
            throw new InvalidOperationException("Resolve future bookings before changing clinic hours.");
        db.ClinicWorkingHours.RemoveRange(
            await db.ClinicWorkingHours.Where(h => h.ClinicId == clinicId).ToListAsync(ct));
        db.ClinicWorkingHours.AddRange(hours.Select(h => new ClinicWorkingHour(clinicId, h.Day, h.Opening, h.Closing)));
        db.Audit(adminId, "ClinicHoursChanged", nameof(Clinic), clinicId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private Clinic Add(IClinovaDbContext db, ClinicDetails details)
    {
        var clinic = new Clinic(details.Name, details.Description, details.Governorate, details.Area,
            details.Address, details.PhoneNumber, details.IsActive, clock.GetUtcNow());
        db.Clinics.Add(clinic);
        return clinic;
    }

    private async Task<Clinic> UpdateAsync(IClinovaDbContext db, int id, ClinicDetails details, CancellationToken ct)
    {
        var clinic = await db.Clinics.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw new KeyNotFoundException();
        if (!details.IsActive && await FutureBookings.AnyAsync(db, null, id, clock.GetUtcNow(), ct))
            throw new InvalidOperationException("Resolve future bookings before deactivating the clinic.");
        clinic.Update(details.Name, details.Description, details.Governorate, details.Area,
            details.Address, details.PhoneNumber, details.IsActive);
        return clinic;
    }

    private static void Validate(ClinicDetails details)
    {
        if (string.IsNullOrWhiteSpace(details.Name) || string.IsNullOrWhiteSpace(details.Governorate) ||
            string.IsNullOrWhiteSpace(details.Area) || string.IsNullOrWhiteSpace(details.Address) ||
            string.IsNullOrWhiteSpace(details.PhoneNumber))
            throw new ArgumentException("Clinic details are required.");
    }

    private static void Validate(IReadOnlyList<WorkingHoursInput> hours)
    {
        var overlapping = hours.GroupBy(h => h.Day).Any(day =>
        {
            var ordered = day.OrderBy(h => h.Opening).ToList();
            return ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.Closing > pair.Second.Opening);
        });
        if (overlapping || hours.Any(h => !Enum.IsDefined(h.Day) || h.Closing <= h.Opening))
            throw new ArgumentException("Working intervals must be valid and must not overlap.");
    }
}
