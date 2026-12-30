using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// What a doctor or receptionist needs to see to run a day at the clinic.
public sealed class AppointmentBoardService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    public async Task<int> CountAllAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var scope = await RequireStaffAsync(db, actor, ct);
        return await (from a in db.Appointments
            join s in scope.Sessions(db) on a.WorkingSessionId equals s.Id
            select a.Id).CountAsync(ct);
    }

    public async Task<IReadOnlyList<AppointmentRow>> AllPageAsync(ClaimsPrincipal actor, int page,
        int pageSize, CancellationToken ct)
    {
        if (page < 0 || pageSize is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(page));
        await using var db = await factory.CreateAsync(ct);
        var scope = await RequireStaffAsync(db, actor, ct);
        return await Rows(db, scope, null, null)
            .Skip(checked(page * pageSize)).Take(pageSize).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AppointmentRow>> ForDayAsync(ClaimsPrincipal actor, DateOnly date,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var scope = await RequireStaffAsync(db, actor, ct);
        var rows = await Rows(db, scope, date, null).ToListAsync(ct);
        return rows.OrderBy(r => r.Start).ThenBy(r => r.QueueNumber).ThenBy(r => r.Id).ToList();
    }

    public async Task<AppointmentRow> FindAsync(ClaimsPrincipal actor, int appointmentId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var scope = await RequireStaffAsync(db, actor, ct);
        return await Rows(db, scope, null, appointmentId).SingleOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException();
    }

    public async Task<IReadOnlyList<StaffSessionView>> SessionsAsync(ClaimsPrincipal actor, DateOnly date,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var scope = await RequireStaffAsync(db, actor, ct);
        return await (from s in scope.Sessions(db).AsNoTracking()
            join d in db.Doctors on s.DoctorId equals d.Id
            join u in db.UserAccounts on d.UserId equals u.Id
            where s.Date == date
            orderby s.StartTime
            select new StaffSessionView(s.Id, s.DoctorId, u.Name, s.Date, s.StartTime,
                s.EndTime, s.BookingType, s.Status, db.Appointments.Count(a => a.WorkingSessionId == s.Id &&
                    a.Status != AppointmentStatus.Cancelled)))
            .ToListAsync(ct);
    }

    // Staff book for a patient who tells them their exact email; there is no patient browsing.
    public async Task<PatientMatch?> FindPatientAsync(ClaimsPrincipal actor, string email, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await RequireStaffAsync(db, actor, ct);
        var normalized = email?.Trim();
        var match = await (from p in db.Patients
            join u in db.UserAccounts on p.UserId equals u.Id
            where u.Email == normalized && u.IsActive
            select new PatientMatch(p.Id, u.Name)).SingleOrDefaultAsync(ct);
        if (match is null) return null;
        db.Audit(await db.RequireUserAsync(actor, ct), "PatientLookedUp", nameof(Patient), match.Id,
            clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return match;
    }

    private static async Task<StaffScope> RequireStaffAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        CancellationToken ct)
    {
        var scope = await StaffScope.ResolveAsync(db, actor, ct);
        // Administrators manage the platform; they do not see individual visits.
        return scope.DoctorId is null && scope.ClinicId is null ? throw new UnauthorizedAccessException() : scope;
    }

    // Newest first. Filtering and ordering come before the projection so the database can run them.
    private static IQueryable<AppointmentRow> Rows(IClinovaDbContext db, StaffScope scope, DateOnly? date,
        int? appointmentId) =>
        from a in db.Appointments.AsNoTracking()
        join s in scope.Sessions(db) on a.WorkingSessionId equals s.Id
        join p in db.Patients on a.PatientId equals p.Id
        join patient in db.UserAccounts on p.UserId equals patient.Id
        join d in db.Doctors on s.DoctorId equals d.Id
        join doctor in db.UserAccounts on d.UserId equals doctor.Id
        join slot in db.AppointmentSlots on a.AppointmentSlotId equals (int?)slot.Id into slots
        from slot in slots.DefaultIfEmpty()
        where (date == null || s.Date == date) && (appointmentId == null || a.Id == appointmentId)
        orderby s.Date descending, (slot == null ? s.StartTime : slot.StartTime) descending, a.Id descending
        select new AppointmentRow(a.Id, p.Id, patient.Name, d.Id,
            doctor.Name, s.Id, a.AppointmentSlotId, s.Date,
            slot == null ? s.StartTime : slot.StartTime, s.BookingType, a.QueueNumber, a.AppointmentType, a.Status,
            a.ConsultationFee,
            db.Payments.Any(x => x.AppointmentId == a.Id && x.TransactionStatus == TransactionStatus.Succeeded),
            db.Payments.Any(x => x.AppointmentId == a.Id && x.TransactionStatus == TransactionStatus.Succeeded &&
                x.IsSimulated));
}
