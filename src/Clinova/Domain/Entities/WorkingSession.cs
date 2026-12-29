using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class WorkingSession
{
    private WorkingSession() { }

    public WorkingSession(
        int doctorId,
        int clinicId,
        int? doctorScheduleId,
        DateOnly date,
        TimeOnly startTime,
        TimeOnly endTime,
        BookingType bookingType,
        int? slotDurationMinutes,
        int? maxCapacity,
        int lastQueueNumber,
        WorkingSessionStatus status)
    {
        DoctorId = doctorId;
        ClinicId = clinicId;
        DoctorScheduleId = doctorScheduleId;
        Date = date;
        StartTime = startTime;
        EndTime = endTime;
        BookingType = bookingType;
        SlotDurationMinutes = slotDurationMinutes;
        MaxCapacity = maxCapacity;
        LastQueueNumber = lastQueueNumber;
        Status = status;
    }

    public int Id { get; private set; }
    public int DoctorId { get; private set; }
    public int ClinicId { get; private set; }
    public int? DoctorScheduleId { get; private set; }
    public DateOnly Date { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public BookingType BookingType { get; private set; }
    public int? SlotDurationMinutes { get; private set; }
    public int? MaxCapacity { get; private set; }
    public int LastQueueNumber { get; private set; }
    public WorkingSessionStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public bool IsOn(DateOnly date) => Date == date;

    public int NextQueueNumber()
    {
        if (BookingType != BookingType.Queue || Status != WorkingSessionStatus.Scheduled)
            throw new InvalidOperationException("Session is not open for queue bookings.");
        return ++LastQueueNumber;
    }

    public void Close()
    {
        if (Status is not (WorkingSessionStatus.Scheduled or WorkingSessionStatus.InProgress))
            throw new InvalidOperationException("Session is already closed.");
        Status = WorkingSessionStatus.Completed;
    }
}
