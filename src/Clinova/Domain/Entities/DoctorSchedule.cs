using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class DoctorSchedule
{
    private DoctorSchedule() { }

    public DoctorSchedule(
        int doctorId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        BookingType bookingType,
        int? slotDurationMinutes,
        int? maxCapacity,
        bool isActive)
    {
        DoctorId = doctorId;
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
        BookingType = bookingType;
        SlotDurationMinutes = slotDurationMinutes;
        MaxCapacity = maxCapacity;
        IsActive = isActive;
    }

    public int Id { get; private set; }
    public int DoctorId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public BookingType BookingType { get; private set; }
    public int? SlotDurationMinutes { get; private set; }
    public int? MaxCapacity { get; private set; }
    public bool IsActive { get; private set; }

    public void Deactivate() => IsActive = false;
}
