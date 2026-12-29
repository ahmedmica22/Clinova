using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class AppointmentSlot
{
    private AppointmentSlot() { }

    public AppointmentSlot(
        int workingSessionId,
        TimeOnly startTime,
        TimeOnly endTime,
        bool isBlocked)
    {
        WorkingSessionId = workingSessionId;
        StartTime = startTime;
        EndTime = endTime;
        IsBlocked = isBlocked;
    }

    public int Id { get; private set; }
    public int WorkingSessionId { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public bool IsBlocked { get; private set; }
}
