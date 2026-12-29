using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Payment totals limited to what the actor may see.
public sealed class RevenueReportService(IClinovaDbContextFactory factory)
{
    public async Task<RevenueView> GetAsync(ClaimsPrincipal actor, DateOnly from, DateOnly to, CancellationToken ct)
    {
        if (to < from || to.DayNumber - from.DayNumber > 366)
            throw new ArgumentException("Choose a date range of up to one year.");
        await using var db = await factory.CreateAsync(ct);
        var scope = await StaffScope.ResolveAsync(db, actor, ct);
        var start = ClinicTime.StartOfDay(from);
        var end = ClinicTime.StartOfDay(to.AddDays(1));
        var totals = await (from payment in db.Payments
            join a in db.Appointments on payment.AppointmentId equals a.Id
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            where payment.TransactionStatus == TransactionStatus.Succeeded &&
                  payment.PaidAt >= start && payment.PaidAt < end &&
                  (scope.DoctorId == null || s.DoctorId == scope.DoctorId) &&
                  (scope.ClinicId == null || s.ClinicId == scope.ClinicId)
            group payment by payment.IsSimulated into grouped
            select new { Simulated = grouped.Key, Total = grouped.Sum(p => p.Amount), Count = grouped.Count() })
            .ToListAsync(ct);
        var real = totals.SingleOrDefault(t => !t.Simulated);
        var simulated = totals.SingleOrDefault(t => t.Simulated);
        return new(from, to, real?.Total ?? 0, real?.Count ?? 0, simulated?.Total ?? 0, simulated?.Count ?? 0);
    }
}
