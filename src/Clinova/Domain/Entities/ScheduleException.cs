using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class ScheduleException
{
    private ScheduleException() { }

    public ScheduleException(
        int doctorId,
        DateOnly date,
        TimeOnly? startTime,
        TimeOnly? endTime,
        ScheduleExceptionType exceptionType,
        string? reason)
    {
        DoctorId = doctorId;
        Date = date;
        StartTime = startTime;
        EndTime = endTime;
        ExceptionType = exceptionType;
        Reason = reason;
    }

    public int Id { get; private set; }
    public int DoctorId { get; private set; }
    public DateOnly Date { get; private set; }
    public TimeOnly? StartTime { get; private set; }
    public TimeOnly? EndTime { get; private set; }
    public ScheduleExceptionType ExceptionType { get; private set; }
    public string? Reason { get; private set; }
}
