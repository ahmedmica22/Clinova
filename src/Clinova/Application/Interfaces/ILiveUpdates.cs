namespace Clinova.Application.Interfaces;

public enum LiveTopic
{
    Appointment = 1,
    Payment = 2,
    Notification = 4
}

// Says only that something changed. Screens then read the current data through authorized calls.
public sealed record LiveUpdate(LiveTopic Topic, int? AppointmentId = null, int? SessionId = null);

public interface ILiveUpdates
{
    Task ToUsersAsync(IReadOnlyCollection<string> userIds, LiveUpdate update);
}
