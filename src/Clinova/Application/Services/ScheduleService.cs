using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// A doctor's weekly templates and date exceptions.
public sealed class ScheduleService(IClinovaDbContextFactory factory)
{
    public async Task<OwnScheduleView> OwnScheduleAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var doctor = await ScheduleRules.OwnDoctorAsync(db, actor, ct);
        var templates = await db.DoctorSchedules.AsNoTracking().Where(s => s.DoctorId == doctor.Id)
            .Select(s => new ScheduleTemplateView(s.Id, s.DayOfWeek, s.StartTime, s.EndTime, s.BookingType,
                s.SlotDurationMinutes, s.MaxCapacity, s.IsActive))
            .ToListAsync(ct);
        var exceptions = await db.ScheduleExceptions.AsNoTracking().Where(s => s.DoctorId == doctor.Id)
            .Select(s => new ScheduleExceptionView(s.Id, s.Date, s.StartTime, s.EndTime, s.ExceptionType, s.Reason))
            .ToListAsync(ct);
        return new(templates, exceptions);
    }

    public async Task<int> AddScheduleAsync(ClaimsPrincipal actor, ScheduleInput input, CancellationToken ct)
    {
        ScheduleRules.Validate(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var doctor = await ScheduleRules.OwnDoctorAsync(db, actor, ct);
        if (doctor.ClinicId is not int clinicId ||
            !await ScheduleRules.FitsClinicHoursAsync(db, clinicId, input, ct))
            throw new InvalidOperationException("Schedule must fit clinic hours.");
        if (await db.DoctorSchedules.AnyAsync(s => s.DoctorId == doctor.Id && s.IsActive &&
            s.DayOfWeek == input.Day && s.StartTime < input.End && input.Start < s.EndTime, ct))
            throw new InvalidOperationException("Schedules overlap.");
        var schedule = new DoctorSchedule(doctor.Id, input.Day, input.Start, input.End, input.Type,
            input.SlotMinutes, input.Capacity, true);
        db.DoctorSchedules.Add(schedule);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return schedule.Id;
    }

    public async Task DeactivateScheduleAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var doctor = await ScheduleRules.OwnDoctorAsync(db, actor, ct);
        var schedule = await db.DoctorSchedules.SingleOrDefaultAsync(s => s.Id == id && s.DoctorId == doctor.Id, ct)
            ?? throw new KeyNotFoundException();
        schedule.Deactivate();
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<int> AddExceptionAsync(ClaimsPrincipal actor, ExceptionInput input, CancellationToken ct)
    {
        if (!Enum.IsDefined(input.Type) || input.Start.HasValue != input.End.HasValue ||
            input.Start is not null && input.End <= input.Start)
            throw new ArgumentException("Invalid exception interval.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var doctor = await ScheduleRules.OwnDoctorAsync(db, actor, ct);
        if (await db.WorkingSessions.AnyAsync(s => s.DoctorId == doctor.Id && s.Date == input.Date &&
            s.Status != WorkingSessionStatus.Cancelled &&
            (input.Start == null || s.StartTime < input.End && input.Start < s.EndTime), ct))
            throw new InvalidOperationException("Resolve existing sessions before adding an exception.");
        var item = new ScheduleException(doctor.Id, input.Date, input.Start, input.End, input.Type, input.Reason);
        db.ScheduleExceptions.Add(item);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return item.Id;
    }
}
