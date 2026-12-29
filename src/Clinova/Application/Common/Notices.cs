using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// Notification wording and recipients. Entries join the caller's unit of work, so they commit with it.
internal static class Notices
{
    private static readonly TimeSpan ReminderLead = TimeSpan.FromHours(24);

    public static void Add(IClinovaDbContext db, string userId, int? appointmentId, NotificationType type,
        DateTimeOffset now, bool approved = true)
    {
        var (title, message) = Text(type, approved);
        db.Notifications.Add(new Notification(userId, appointmentId, type, title, message, now));
    }

    public static async Task BookedAsync(IClinovaDbContext db, Appointment appointment, DateTimeOffset now,
        CancellationToken ct)
    {
        var audience = await AppointmentAudience.ResolveAsync(db, appointment, ct);
        Add(db, audience.Patient, appointment.Id, NotificationType.AppointmentConfirmed, now);
        foreach (var userId in audience.Reception.Prepend(audience.Doctor))
            Add(db, userId, appointment.Id, NotificationType.NewBooking, now);
        await RemindAsync(db, appointment, audience.Patient, now, ct);
    }

    public static async Task CancelledAsync(IClinovaDbContext db, Appointment appointment, DateTimeOffset now,
        CancellationToken ct)
    {
        var audience = await AppointmentAudience.ResolveAsync(db, appointment, ct);
        Add(db, audience.Patient, appointment.Id, NotificationType.AppointmentCancelled, now);
        Add(db, audience.Doctor, appointment.Id, NotificationType.AppointmentCancelled, now);
    }

    public static async Task RescheduledAsync(IClinovaDbContext db, Appointment replacement, DateTimeOffset now,
        CancellationToken ct)
    {
        var audience = await AppointmentAudience.ResolveAsync(db, replacement, ct);
        Add(db, audience.Patient, replacement.Id, NotificationType.AppointmentRescheduled, now);
        Add(db, audience.Doctor, replacement.Id, NotificationType.AppointmentRescheduled, now);
        await RemindAsync(db, replacement, audience.Patient, now, ct);
    }

    // A booking made within a day of the visit needs no reminder.
    private static async Task RemindAsync(IClinovaDbContext db, Appointment appointment, string userId,
        DateTimeOffset now, CancellationToken ct)
    {
        var session = await db.WorkingSessions.SingleAsync(s => s.Id == appointment.WorkingSessionId, ct);
        var start = appointment.AppointmentSlotId is int slotId
            ? await db.AppointmentSlots.Where(s => s.Id == slotId).Select(s => s.StartTime).SingleAsync(ct)
            : session.StartTime;
        var remindAt = ClinicTime.ToUtc(session.Date, start) - ReminderLead;
        if (remindAt <= now) return;
        var (title, message) = Text(NotificationType.AppointmentReminder, true);
        db.Notifications.Add(new Notification(userId, appointment.Id, NotificationType.AppointmentReminder,
            title, message, now, remindAt));
    }

    private static (string Title, string Message) Text(NotificationType type, bool approved) => type switch
    {
        NotificationType.AppointmentConfirmed => ("Appointment confirmed", "Your appointment is booked."),
        NotificationType.AppointmentCancelled => ("Appointment cancelled", "An appointment was cancelled."),
        NotificationType.AppointmentRescheduled => ("Appointment rescheduled", "An appointment has a new time."),
        NotificationType.AppointmentReminder => ("Appointment reminder", "You have an appointment within a day."),
        NotificationType.QueueUpdated => ("Queue update", "You are next in the queue."),
        NotificationType.PrescriptionAvailable =>
            ("Prescription available", "A prescription is available in your visit history."),
        NotificationType.DoctorVerificationUpdated => ("Doctor verification", approved
            ? "Your verification was approved." : "Your verification was rejected. Review your profile."),
        NotificationType.NewBooking => ("New booking", "A new appointment was booked."),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
