using Clinova.Domain;
using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Appointment
{
    private Appointment() { }

    // Statuses that free a fixed slot and no longer count as a relationship with the doctor.
    public static readonly AppointmentStatus[] ReleasedStatuses =
        [AppointmentStatus.Cancelled, AppointmentStatus.NoShow];

    // Statuses of a visit that is still to come or under way.
    public static readonly AppointmentStatus[] ActiveStatuses =
        [AppointmentStatus.Confirmed, AppointmentStatus.CheckedIn, AppointmentStatus.InConsultation];

    public void EnsureCanBePaid()
    {
        if (ReleasedStatuses.Contains(Status))
            throw new InvalidOperationException("Cancelled and missed appointments cannot be paid.");
        if (ConsultationFee <= 0)
            throw new InvalidOperationException("There is nothing to pay for this appointment.");
    }

    // The visit itself, not only the booking, must fall inside the follow-up window.
    public bool AllowsFollowUpOn(DateOnly visitDate, int validDays) =>
        CompletedAt is not null && visitDate <= ClinicTime.DateOf(CompletedAt.Value).AddDays(validDays);

    public Appointment(
        int patientId,
        int workingSessionId,
        int? appointmentSlotId,
        int? queueNumber,
        AppointmentType appointmentType,
        int? previousAppointmentId,
        decimal consultationFee,
        DateTimeOffset bookedAt,
        string createdByUserId,
        string? idempotencyKey)
    {
        PatientId = patientId;
        WorkingSessionId = workingSessionId;
        AppointmentSlotId = appointmentSlotId;
        QueueNumber = queueNumber;
        AppointmentType = appointmentType;
        PreviousAppointmentId = previousAppointmentId;
        if (appointmentSlotId.HasValue == queueNumber.HasValue || queueNumber is <= 0)
            throw new ArgumentException("Specify one slot or a positive queue number.");
        if (consultationFee < 0)
            throw new ArgumentOutOfRangeException(nameof(consultationFee));
        if ((appointmentType == AppointmentType.FollowUp) != previousAppointmentId.HasValue)
            throw new ArgumentException("A follow-up must reference a previous appointment.");
        Status = AppointmentStatus.Confirmed;
        ConsultationFee = consultationFee;
        BookedAt = bookedAt;
        CreatedByUserId = createdByUserId;
        IdempotencyKey = idempotencyKey;
    }

    public int Id { get; private set; }
    public int PatientId { get; private set; }
    public int WorkingSessionId { get; private set; }
    public int? AppointmentSlotId { get; private set; }
    public int? QueueNumber { get; private set; }
    public AppointmentType AppointmentType { get; private set; }
    public int? PreviousAppointmentId { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public decimal ConsultationFee { get; private set; }
    public DateTimeOffset BookedAt { get; private set; }
    public DateTimeOffset? CheckedInAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public string CreatedByUserId { get; private set; } = null!;
    public string? IdempotencyKey { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void CheckIn(DateTimeOffset at)
    {
        if (Status != AppointmentStatus.Confirmed)
            throw new InvalidOperationException("Only confirmed appointments can be checked in.");
        Status = AppointmentStatus.CheckedIn;
        CheckedInAt = at;
    }

    public void Cancel(DateTimeOffset at, string? reason)
    {
        if (Status is not (AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn))
            throw new InvalidOperationException("Only appointments before consultation can be cancelled.");
        Status = AppointmentStatus.Cancelled;
        CancelledAt = at;
        CancellationReason = reason;
    }

    public void StartConsultation(DateTimeOffset at)
    {
        if (Status != AppointmentStatus.CheckedIn)
            throw new InvalidOperationException("Check in before starting a consultation.");
        Status = AppointmentStatus.InConsultation;
        StartedAt = at;
    }

    public void MarkNoShow()
    {
        if (Status != AppointmentStatus.Confirmed)
            throw new InvalidOperationException("Only an absent confirmed appointment can be marked no-show.");
        Status = AppointmentStatus.NoShow;
    }

    public void Complete(DateTimeOffset at, MedicalRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (Status != AppointmentStatus.InConsultation || Id == 0 || record.AppointmentId != Id)
            throw new InvalidOperationException(
                "Completion requires an in-progress consultation and its medical record.");
        Status = AppointmentStatus.Completed;
        CompletedAt = at;
    }
}
