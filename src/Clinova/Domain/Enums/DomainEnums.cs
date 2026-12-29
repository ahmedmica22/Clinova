namespace Clinova.Domain.Enums;

public enum BookingType
{
    FixedTimeSlot = 1,
    Queue = 2
}

public enum AppointmentStatus
{
    Confirmed = 1,
    CheckedIn = 2,
    InConsultation = 3,
    Completed = 4,
    Cancelled = 5,
    NoShow = 6
}

public enum AppointmentType
{
    NewConsultation = 1,
    FollowUp = 2
}

public enum DoctorVerificationStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum WorkingSessionStatus
{
    Scheduled = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public enum PaymentMethod
{
    CashAtClinic = 1,
    CardAtClinic = 2,
    OnlineCard = 3
}

public enum TransactionStatus
{
    Pending = 1,
    Succeeded = 2,
    Failed = 3
}

public enum PaymentStatus
{
    Unpaid = 1,
    PartiallyPaid = 2,
    Paid = 3
}

public enum ScheduleExceptionType
{
    Unavailable = 1,
    BlockedInterval = 2
}

public enum DeliveryStatus
{
    NotRequired = 1,
    Pending = 2,
    Sent = 3,
    Failed = 4
}

public enum DevicePlatform
{
    Android = 1,
    IOS = 2
}

public enum SenderType
{
    Patient = 1,
    Assistant = 2
}

public enum Gender
{
    Female = 1,
    Male = 2,
    PreferNotToSay = 3
}

public enum VerificationDocumentType
{
    MedicalLicense = 1,
    QualificationCertificate = 2,
    Other = 3
}

public enum NotificationType
{
    AppointmentConfirmed = 1,
    AppointmentCancelled = 2,
    AppointmentRescheduled = 3,
    AppointmentReminder = 4,
    QueueUpdated = 5,
    PrescriptionAvailable = 6,
    DoctorVerificationUpdated = 7,
    NewBooking = 8
}
