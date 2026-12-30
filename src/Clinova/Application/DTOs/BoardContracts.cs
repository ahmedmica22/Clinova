using Clinova.Domain.Enums;

namespace Clinova.Application.DTOs;

// Read models for screens: names and times instead of bare ids.
public sealed record AppointmentRow(int Id, int PatientId, string Patient, int DoctorId, string Doctor,
    int SessionId, int? SlotId, DateOnly Date, TimeOnly Start, BookingType Mode, int? QueueNumber,
    AppointmentType Type, AppointmentStatus Status, decimal Fee, bool Paid, bool Simulated);

public sealed record StaffSessionView(int Id, int DoctorId, string Doctor, DateOnly Date, TimeOnly Start,
    TimeOnly End, BookingType Type, WorkingSessionStatus Status, int Booked);

public sealed record PatientMatch(int Id, string Name);

public sealed record StatusCount(AppointmentStatus Status, int Count);

public sealed record StatisticsView(IReadOnlyList<StatusCount> Appointments, int Patients, int Doctors,
    int Clinics);

public sealed record DayCount(DateOnly Date, int Count);
