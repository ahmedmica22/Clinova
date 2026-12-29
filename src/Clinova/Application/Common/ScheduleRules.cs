using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// Rules shared by weekly templates and dated sessions.
internal static class ScheduleRules
{
    public static void Validate(ScheduleInput input)
    {
        if (!Enum.IsDefined(input.Day) || input.End <= input.Start ||
            input.Type == BookingType.FixedTimeSlot && (input.SlotMinutes is null or <= 0 ||
                input.Capacity is not null || input.SlotMinutes > (input.End - input.Start).TotalMinutes) ||
            input.Type == BookingType.Queue && (input.Capacity is null or <= 0 || input.SlotMinutes is not null) ||
            !Enum.IsDefined(input.Type))
            throw new ArgumentException("Invalid schedule interval or booking mode.");
    }

    public static async Task<Doctor> OwnDoctorAsync(IClinovaDbContext db, ClaimsPrincipal actor, CancellationToken ct)
    {
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
        return await db.Doctors.SingleOrDefaultAsync(d => d.UserId == userId, ct)
            ?? throw new UnauthorizedAccessException();
    }

    public static Task<bool> FitsClinicHoursAsync(IClinovaDbContext db, int clinicId, ScheduleInput input,
        CancellationToken ct) =>
        db.ClinicWorkingHours.AnyAsync(h => h.ClinicId == clinicId && h.DayOfWeek == input.Day &&
            h.OpeningTime <= input.Start && h.ClosingTime >= input.End, ct);
}
