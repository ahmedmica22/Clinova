namespace Clinova.Application.Interfaces;

public enum LiveTopic
{
    Appointment = 1,
    Payment = 2,
    Availability = 3,
    Notification = 4
}

// Says only that something changed. Clients fetch the current data through authorized calls.
public sealed record LiveUpdate(LiveTopic Topic, int? AppointmentId = null, int? SessionId = null);

public interface ILiveUpdates
{
    Task ToUsersAsync(IReadOnlyCollection<string> userIds, LiveUpdate update);
    Task ToAllPatientsAsync(LiveUpdate update);
}
