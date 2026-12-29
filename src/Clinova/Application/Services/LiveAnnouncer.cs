using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Clinova.Application.Services;

// Tells connected users about committed changes. A failure here never undoes the change.
public sealed class LiveAnnouncer(IClinovaDbContextFactory factory, ILiveUpdates live, ILogger<LiveAnnouncer> logger)
{
    public Task AppointmentAsync(int appointmentId, LiveTopic topic = LiveTopic.Appointment) => TryAsync(async () =>
    {
        await using var db = await factory.CreateAsync(CancellationToken.None);
        var appointment = await db.Appointments.AsNoTracking().SingleAsync(a => a.Id == appointmentId);
        var audience = await AppointmentAudience.ResolveAsync(db, appointment, CancellationToken.None);
        await live.ToUsersAsync(audience.Everyone, new(topic, appointment.Id, appointment.WorkingSessionId));
        // A queue change moves everyone waiting in the same session.
        if (topic != LiveTopic.Appointment) return;
        await live.ToAllPatientsAsync(new(LiveTopic.Availability, SessionId: appointment.WorkingSessionId));
    });

    public Task AvailabilityAsync(int sessionId) =>
        TryAsync(() => live.ToAllPatientsAsync(new(LiveTopic.Availability, SessionId: sessionId)));

    public Task NotificationAsync(string userId) =>
        TryAsync(() => live.ToUsersAsync([userId], new(LiveTopic.Notification)));

    private async Task TryAsync(Func<Task> send)
    {
        try { await send(); }
        catch (Exception exception) { logger.LogWarning(exception, "A live update could not be sent."); }
    }
}
