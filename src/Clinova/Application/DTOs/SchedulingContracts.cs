using Clinova.Domain.Enums;

namespace Clinova.Application.DTOs;

public sealed record ScheduleInput(DayOfWeek Day, TimeOnly Start, TimeOnly End, BookingType Type,
    int? SlotMinutes, int? Capacity);
public sealed record ExceptionInput(DateOnly Date, TimeOnly? Start, TimeOnly? End,
    ScheduleExceptionType Type, string? Reason);
public sealed record SessionInput(DateOnly Date, ScheduleInput Schedule, int? ScheduleId);
public sealed record BookingInput(int WorkingSessionId, int? SlotId, int? PatientId, string IdempotencyKey);
public sealed record PatientQueueView(int AppointmentId, int QueueNumber, AppointmentStatus Status, int Ahead);

public sealed record BookingView(int Id, int PatientId, int WorkingSessionId, int? SlotId,
    int? QueueNumber, AppointmentStatus Status, decimal Fee);
public sealed record SlotView(int Id, TimeOnly Start, TimeOnly End, bool Available);
public sealed record SessionView(int Id, int DoctorId, int ClinicId, DateOnly Date, TimeOnly Start,
    TimeOnly End, BookingType Type, int? Capacity, IReadOnlyList<SlotView> Slots);
public sealed record QueueEntry(int AppointmentId, int QueueNumber, int Position);
public sealed record ScheduleTemplateView(int Id, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime,
    BookingType BookingType, int? SlotDurationMinutes, int? MaxCapacity, bool IsActive);
public sealed record ScheduleExceptionView(int Id, DateOnly Date, TimeOnly? StartTime, TimeOnly? EndTime,
    ScheduleExceptionType ExceptionType, string? Reason);
public sealed record OwnScheduleView(IReadOnlyList<ScheduleTemplateView> Templates,
    IReadOnlyList<ScheduleExceptionView> Exceptions);
// What a patient needs to recognise a booking and decide what to do with it.
public sealed record PatientAppointmentView(int Id, int DoctorId, string Doctor, string Clinic, DateOnly Date,
    TimeOnly Start, BookingType BookingType, AppointmentType Type, int? QueueNumber, AppointmentStatus Status,
    decimal Fee, bool IsPaid, bool IsReviewed);
