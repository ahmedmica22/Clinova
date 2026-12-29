# Clinova database model — V1.1

Database: ClinovaDb. 27 logical entities plus Identity infrastructure. Types are logical C# types; configure SQL Server physical types/lengths and Fluent API. ApplicationUser and Role belong to Infrastructure.Identity; business entities belong to Domain. The DBML and ERD are logical representations, not generated migrations.

PK = primary key; FK = foreign key; UQ = unique; ? = nullable. Use decimal(18,2) money and UTC DateTimeOffset event timestamps; local session dates/times.

## Identity & clinic

### ApplicationUser
Authentication account; extends IdentityUser.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | string | PK | Identity account identifier |
| FirstName | string | Required | Given name |
| LastName | string | Required | Family name |
| Email | string? | Identity | Email / normalized email inherited |
| PhoneNumber | string? | Identity | Inherited phone number |
| PasswordHash | string? | Identity | Inherited hash; never plaintext |
| ProfileImageUrl | string? | Optional | Profile image reference |
| IsActive | bool | Required | Account enabled |
| CreatedAt | DateTimeOffset | Required | Account creation timestamp |

Default Identity table: AspNetUsers. Other inherited security and concurrency fields remain in the Identity schema.

### Role
IdentityRole; represents application permissions.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | string | PK | Identity role identifier |
| Name | string? | Identity | Patient, Doctor, Receptionist or Admin |
| NormalizedName | string? | Unique (non-null) | Normalized role name |
| ConcurrencyStamp | string? | Identity | Identity concurrency value |

Default Identity table: AspNetRoles. UserRole (AspNetUserRoles) is the infrastructure join with composite PK (UserId, RoleId).

### Patient
Patient business profile linked to one account.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Patient identifier |
| UserId | string | FK, UQ | ApplicationUser.Id |
| DateOfBirth | DateOnly | Required | Date of birth |
| Gender | Gender | Required | Gender enum |

### Doctor
Doctor profile, verification and current clinic assignment.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Doctor identifier |
| UserId | string | FK, UQ | ApplicationUser.Id |
| ClinicId | int? | FK | Clinic.Id; optional while pending |
| SpecialtyId | int | FK | Specialty.Id |
| Biography | string? | Optional | Public biography |
| Qualifications | string | Required | Professional qualifications |
| YearsOfExperience | int | Check >= 0 | Years of experience |
| ConsultationFee | decimal | Check >= 0 | Current consultation fee |
| FollowUpFee | decimal | Check >= 0 | Current follow-up fee |
| FollowUpValidDays | int | Check >= 0 | Eligibility window |
| VerificationStatus | DoctorVerificationStatus | Required | Pending, Approved, Rejected |
| RejectionReason | string? | Optional | Reason for rejection |
| VerifiedAt | DateTimeOffset? | Optional | Review timestamp |
| VerifiedByUserId | string? | FK | ApplicationUser.Id (admin) |

One current clinic per doctor. Approved, active doctor and clinic plus schedule required for bookings.

### Receptionist
Optional clinic reception profile.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Receptionist identifier |
| UserId | string | FK, UQ | ApplicationUser.Id |
| ClinicId | int | FK | Clinic.Id |

### Clinic
Clinic managed by platform admins.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Clinic identifier |
| Name | string | Required | Clinic name |
| Description | string? | Optional | Public description |
| Governorate | string | Required | Location filter |
| Area | string | Required | Location filter |
| Address | string | Required | Street address |
| PhoneNumber | string | Required | Clinic contact |
| IsActive | bool | Required | Booking eligibility |
| CreatedAt | DateTimeOffset | Required | Creation timestamp |

### Specialty
Medical specialty master data.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Specialty identifier |
| Name | string | Required, UQ | Specialty name |
| Description | string? | Optional | Description |
| IsActive | bool | Required | Availability in search |

### DoctorVerificationDocument
Private supporting documents submitted by doctors.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Document identifier |
| DoctorId | int | FK | Doctor.Id |
| DocumentType | VerificationDocumentType | Required | Document category |
| FileUrl | string | Required | Protected storage reference |
| UploadedAt | DateTimeOffset | Required | Upload timestamp |

File access must be authorized; never expose the verification file through a public URL.

### ClinicWorkingHour
Recurring opening hours per day and interval.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Interval identifier |
| ClinicId | int | FK | Clinic.Id |
| DayOfWeek | DayOfWeek | Required | Day of week |
| OpeningTime | TimeOnly | Required | Local opening time |
| ClosingTime | TimeOnly | Check > OpeningTime | Local closing time |

Allow multiple non-overlapping intervals per day; overnight shifts are out of the initial model.

## Scheduling & bookings

### DoctorSchedule
Recurring weekly schedule template.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Schedule identifier |
| DoctorId | int | FK | Doctor.Id |
| DayOfWeek | DayOfWeek | Required | Recurring local day |
| StartTime | TimeOnly | Required | Local start |
| EndTime | TimeOnly | Check > StartTime | Local end |
| BookingType | BookingType | Required | FixedTimeSlot or Queue |
| SlotDurationMinutes | int? | Conditional | Positive for fixed slots only |
| MaxCapacity | int? | Conditional | Positive for queue only |
| IsActive | bool | Required | Template enabled |

Separate intervals represent breaks. Schedule intervals must not overlap and must fit clinic hours.

### ScheduleException
Date-specific closure or blocked interval.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Exception identifier |
| DoctorId | int | FK | Doctor.Id |
| Date | DateOnly | Required | Local exception date |
| StartTime | TimeOnly? | Conditional | Null for all-day exception |
| EndTime | TimeOnly? | Conditional | Null for all-day exception |
| ExceptionType | ScheduleExceptionType | Required | Unavailable or blocked interval |
| Reason | string? | Optional | Administrative reason |

Special replacement sessions can be created directly as WorkingSession rows (no template). Existing bookings must be handled explicitly.

### WorkingSession
Actual dated work period, with historical clinic assignment.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Session identifier |
| DoctorId | int | FK | Doctor.Id |
| ClinicId | int | FK | Clinic.Id at session time |
| DoctorScheduleId | int? | FK | Source schedule, if generated |
| Date | DateOnly | Required | Local session date |
| StartTime | TimeOnly | Required | Local start |
| EndTime | TimeOnly | Check > StartTime | Local end |
| BookingType | BookingType | Required | One method per session |
| SlotDurationMinutes | int? | Conditional | Fixed slot duration |
| MaxCapacity | int? | Conditional | Queue capacity |
| LastQueueNumber | int | Check >= 0 | Monotonic queue sequence |
| Status | WorkingSessionStatus | Required | Scheduled, InProgress, Completed, Cancelled |
| RowVersion | byte[] | Concurrency | SQL Server rowversion |

Do not overlap sessions per doctor. Preserve clinic and times for historical appointments.

### AppointmentSlot
Exclusive fixed time interval within a fixed-slot session.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Slot identifier |
| WorkingSessionId | int | FK | WorkingSession.Id |
| StartTime | TimeOnly | Required | Local slot start |
| EndTime | TimeOnly | Check > StartTime | Local slot end |
| IsBlocked | bool | Required | Administrative block |

Alternate key (WorkingSessionId, Id) supports the appointment composite FK; unique session/time. No IsBooked flag: derive from reservations.

### Appointment
Shared reservation for fixed slots and queue bookings.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Booking identifier |
| PatientId | int | FK | Patient.Id |
| WorkingSessionId | int | FK | WorkingSession.Id |
| AppointmentSlotId | int? | FK, conditional | Fixed slot only |
| QueueNumber | int? | Conditional | Queue only; positive |
| AppointmentType | AppointmentType | Required | NewConsultation or FollowUp |
| PreviousAppointmentId | int? | FK | Original completed consultation |
| Status | AppointmentStatus | Required | Booking lifecycle |
| ConsultationFee | decimal | Check >= 0 | Historical fee snapshot |
| BookedAt | DateTimeOffset | Required | Booking timestamp |
| CheckedInAt | DateTimeOffset? | Optional | Arrival timestamp |
| StartedAt | DateTimeOffset? | Optional | Consultation start |
| CompletedAt | DateTimeOffset? | Optional | Consultation end |
| CancelledAt | DateTimeOffset? | Optional | Cancellation timestamp |
| CancellationReason | string? | Optional | Cancellation reason |
| CreatedByUserId | string | FK | Account creating the booking |
| IdempotencyKey | string? | UQ per creator | Retry protection |
| RowVersion | byte[] | Concurrency | SQL Server rowversion |

Exactly one slot or queue number; slot must belong to session. Filtered unique indexes on active slots and non-null session/queue pairs. Follow-up must refer to eligible completed consultation.

## Clinical & payments

### MedicalRecord
Clinical information linked to a single consultation.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Record identifier |
| AppointmentId | int | FK, UQ | Appointment.Id |
| Symptoms | string | Required | Presenting symptoms |
| Diagnosis | string | Required | Doctor assessment |
| ClinicalNotes | string? | Optional | Private clinical notes |
| TreatmentPlan | string? | Optional | Treatment plan |
| FollowUpRecommendations | string? | Optional | Follow-up instructions |
| PatientSummary | string? | Optional | Patient-facing summary |
| CreatedAt | DateTimeOffset | Required | Creation timestamp |
| UpdatedAt | DateTimeOffset? | Optional | Last update |
| RowVersion | byte[] | Concurrency | SQL Server rowversion |

Record required for Completed appointment. Restrict clinical access; revisions preserve old content.

### MedicalAccessConsent
Patient permission for access by another doctor.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Consent identifier |
| PatientId | int | FK | Patient.Id |
| DoctorId | int | FK | Doctor.Id |
| GrantedAt | DateTimeOffset | Required | Consent start |
| ExpiresAt | DateTimeOffset? | Optional | Expiry |
| RevokedAt | DateTimeOffset? | Optional | Revocation timestamp |

Not used in the current version: the approved rule grants record access through the patient's booking with the doctor. The table is kept for a possible explicit consent step.

### Prescription
Optional prescription linked to medical record.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Prescription identifier |
| MedicalRecordId | int | FK | MedicalRecord.Id |
| GeneralInstructions | string? | Optional | Overall instructions |
| CreatedAt | DateTimeOffset | Required | Creation timestamp |
| RowVersion | byte[] | Concurrency | Concurrent edits protection |

Final prescriptions require at least one item; only authorized doctor may write.

### PrescriptionItem
One medication line of a prescription.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Item identifier |
| PrescriptionId | int | FK | Prescription.Id |
| MedicationName | string | Required | Medication name |
| Dosage | string | Required | Doctor-specified dosage |
| Frequency | string | Required | Doctor-specified frequency |
| Duration | string | Required | Doctor-specified duration |
| Instructions | string? | Optional | Item instructions |

### MedicalRecordRevision
Immutable previous version of a medical record.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Revision identifier |
| MedicalRecordId | int | FK | MedicalRecord.Id |
| VersionNumber | int | UQ per record | Revision sequence |
| Symptoms | string | Required | Prior symptoms |
| Diagnosis | string | Required | Prior diagnosis |
| ClinicalNotes | string? | Optional | Prior notes |
| TreatmentPlan | string? | Optional | Prior treatment plan |
| FollowUpRecommendations | string? | Optional | Prior recommendations |
| PatientSummary | string? | Optional | Prior patient summary |
| ChangedByUserId | string | FK | ApplicationUser.Id |
| ChangedAt | DateTimeOffset | Required | Revision timestamp |

### PrescriptionRevision
Immutable historical prescription snapshot.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Revision identifier |
| PrescriptionId | int | FK | Prescription.Id |
| VersionNumber | int | UQ per prescription | Revision sequence |
| GeneralInstructions | string? | Optional | Prior general instructions |
| PreviousItemsSnapshot | string | Required, JSON | Prior medication lines |
| ChangedByUserId | string | FK | ApplicationUser.Id |
| ChangedAt | DateTimeOffset | Required | Revision timestamp |

JSON is a historical snapshot, not the storage model for current prescription items.

### Payment
Payment or simulated payment attempt for an appointment.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Payment identifier |
| AppointmentId | int | FK | Appointment.Id |
| Amount | decimal | Check > 0 | Attempt amount |
| PaymentMethod | PaymentMethod | Required | Cash, card at clinic, mock online |
| TransactionStatus | TransactionStatus | Required | Pending, Succeeded, Failed |
| TransactionReference | string? | Optional, UQ | Provider or mock reference |
| IdempotencyKey | string | UQ per appointment | Retry protection |
| IsSimulated | bool | Required | True for mock online payments |
| CreatedAt | DateTimeOffset | Required | Attempt timestamp |
| PaidAt | DateTimeOffset? | Conditional | Success timestamp |
| RecordedByUserId | string | FK | Account initiating/recording payment |

Never accept real card data in the mock flow. Failed attempts do not count. Simulation may show paid in demo mode only; it is not settlement. Payment status is derived from successful eligible amounts.

### Review
One patient review for a completed visit.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Review identifier |
| AppointmentId | int | FK, UQ | Appointment.Id |
| Rating | int | Check 1-5 | Rating |
| Comment | string? | Optional | Review text |
| IsVisible | bool | Required | Moderation visibility |
| CreatedAt | DateTimeOffset | Required | Creation timestamp |
| UpdatedAt | DateTimeOffset? | Optional | Last change |

## Communication & AI

### Notification
In-app notification and durable reminder/delivery state.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Notification identifier |
| UserId | string | FK | ApplicationUser.Id |
| AppointmentId | int? | FK | Appointment.Id, when relevant |
| Title | string | Required | Non-sensitive title |
| Message | string | Required | Non-sensitive content |
| NotificationType | NotificationType | Required | Event category |
| IsRead | bool | Required | Read status |
| CreatedAt | DateTimeOffset | Required | Creation timestamp |
| ReadAt | DateTimeOffset? | Optional | Read timestamp |
| ScheduledAt | DateTimeOffset? | Optional | Reminder due time |
| DeliveryStatus | DeliveryStatus | Required | NotRequired, Pending, Sent, Failed |
| AttemptCount | int | Check >= 0 | Delivery attempts |
| NextAttemptAt | DateTimeOffset? | Optional | Retry schedule |
| SentAt | DateTimeOffset? | Optional | Accepted by push provider |

Durable delivery status supports BackgroundService retries. Sent does not imply device receipt.

### DeviceToken
FCM registration token for a mobile device.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Token identifier |
| UserId | string | FK | ApplicationUser.Id |
| Token | string | Required | FCM registration token |
| TokenHash | string | Required, UQ | SHA-256 digest for uniqueness |
| Platform | DevicePlatform | Required | Android or iOS |
| IsActive | bool | Required | Active registration |
| UpdatedAt | DateTimeOffset | Required | Last token refresh |

### Conversation
A patient-owned clinic assistant conversation.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Conversation identifier |
| PatientId | int | FK | Patient.Id |
| Title | string | Required | Conversation title |
| CreatedAt | DateTimeOffset | Required | Creation timestamp |
| UpdatedAt | DateTimeOffset | Required | Latest activity |

### ChatMessage
Message within an AI conversation.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | int | PK | Message identifier |
| ConversationId | int | FK | Conversation.Id |
| SenderType | SenderType | Required | Patient or Assistant |
| Content | string | Required | Permitted stored message |
| CreatedAt | DateTimeOffset | Required | Message timestamp |

Filter sensitive inputs before external calls; Gemini is limited to public/admin tasks and synthetic test data.

### AuditLog
Append-oriented business event audit trail.

| Property | C# type | Key/rule | Meaning |
|---|---|---|---|
| Id | long | PK | Audit identifier |
| UserId | string? | FK | Actor, null for system |
| Action | string | Required | Performed operation |
| EntityName | string | Required | Logical entity name |
| EntityId | string | Required | Target identifier, not a physical FK |
| Description | string? | Optional | Non-sensitive event details |
| CreatedAt | DateTimeOffset | Required | Event timestamp |

Do not log passwords, card information or clinical payloads. Protect against unauthorized changes.

## Relationship register

| Parent (referenced) | Dependent | Foreign key | Parent cardinality | Dependent cardinality |
|---|---|---|---|---|
| ApplicationUser | Patient | UserId | 1 | 0..1 |
| ApplicationUser | Doctor | UserId | 1 | 0..1 |
| ApplicationUser | Receptionist | UserId | 1 | 0..1 |
| ApplicationUser | UserRole | UserId | 1 | 0..* |
| Role | UserRole | RoleId | 1 | 0..* |
| Clinic | Doctor | ClinicId | 0..1 | 0..* |
| Clinic | Receptionist | ClinicId | 1 | 0..* |
| Clinic | ClinicWorkingHour | ClinicId | 1 | 0..* |
| Specialty | Doctor | SpecialtyId | 1 | 0..* |
| Doctor | DoctorVerificationDocument | DoctorId | 1 | 0..* |
| ApplicationUser | Doctor | VerifiedByUserId | 0..1 | 0..* |
| Doctor | DoctorSchedule | DoctorId | 1 | 0..* |
| Doctor | ScheduleException | DoctorId | 1 | 0..* |
| Doctor | WorkingSession | DoctorId | 1 | 0..* |
| Clinic | WorkingSession | ClinicId | 1 | 0..* |
| DoctorSchedule | WorkingSession | DoctorScheduleId | 0..1 | 0..* |
| WorkingSession | AppointmentSlot | WorkingSessionId | 1 | 0..* |
| WorkingSession | Appointment | WorkingSessionId | 1 | 0..* |
| AppointmentSlot | Appointment | AppointmentSlotId | 0..1 | 0..* |
| Patient | Appointment | PatientId | 1 | 0..* |
| Appointment | Appointment | PreviousAppointmentId | 0..1 | 0..* |
| ApplicationUser | Appointment | CreatedByUserId | 1 | 0..* |
| Appointment | MedicalRecord | AppointmentId | 1 | 0..1 |
| MedicalRecord | MedicalRecordRevision | MedicalRecordId | 1 | 0..* |
| MedicalRecord | Prescription | MedicalRecordId | 1 | 0..* |
| Prescription | PrescriptionItem | PrescriptionId | 1 | 1..* |
| Prescription | PrescriptionRevision | PrescriptionId | 1 | 0..* |
| Patient | MedicalAccessConsent | PatientId | 1 | 0..* |
| Doctor | MedicalAccessConsent | DoctorId | 1 | 0..* |
| ApplicationUser | MedicalRecordRevision | ChangedByUserId | 1 | 0..* |
| ApplicationUser | PrescriptionRevision | ChangedByUserId | 1 | 0..* |
| Appointment | Payment | AppointmentId | 1 | 0..* |
| ApplicationUser | Payment | RecordedByUserId | 1 | 0..* |
| Appointment | Review | AppointmentId | 1 | 0..1 |
| ApplicationUser | Notification | UserId | 1 | 0..* |
| Appointment | Notification | AppointmentId | 0..1 | 0..* |
| ApplicationUser | DeviceToken | UserId | 1 | 0..* |
| Patient | Conversation | PatientId | 1 | 0..* |
| Conversation | ChatMessage | ConversationId | 1 | 0..* |
| ApplicationUser | AuditLog | UserId | 0..1 | 0..* |

## Enums

- BookingType: FixedTimeSlot = 1, Queue = 2.
- AppointmentStatus: Confirmed, CheckedIn, InConsultation, Completed, Cancelled, NoShow.
- AppointmentType: NewConsultation, FollowUp.
- DoctorVerificationStatus: Pending, Approved, Rejected.
- WorkingSessionStatus: Scheduled, InProgress, Completed, Cancelled.
- PaymentMethod: CashAtClinic, CardAtClinic, OnlineCard.
- TransactionStatus: Pending, Succeeded, Failed.
- PaymentStatus (derived): Unpaid, PartiallyPaid, Paid; mock paid must be distinct from real settlement.
- ScheduleExceptionType: Unavailable, BlockedInterval.
- DeliveryStatus: NotRequired, Pending, Sent, Failed.
- DevicePlatform: Android, IOS. SenderType: Patient, Assistant.
- Gender, VerificationDocumentType, NotificationType: confirm exact choices before implementation.

## Critical integrity constraints

- Unique profile UserId per type, unique Review.AppointmentId and MedicalRecord.AppointmentId, rating in 1–5, fees >= 0, payment > 0, start < end.
- Conditional fields: one appointment slot or queue number, never both or neither. Session type matches appointment variant. Fixed slots belong to session through composite FK (WorkingSessionId, AppointmentSlotId) referencing alternate key (WorkingSessionId, Id).
- Filtered unique index on active fixed appointments (slot ID not null, statuses Confirmed, CheckedIn, InConsultation and Completed); allow multiple historical cancellations but never two active reservations. Unique filtered (WorkingSessionId, QueueNumber) when QueueNumber is not null. Do not recycle queue numbers.
- Capacity check, LastQueueNumber increment and booking insert must be atomic under concurrent requests. Use transaction and suitable concurrency strategy; RowVersion alone does not protect unrelated inserts. Fixed patient overlap checks and doctor session overlap need cross-row concurrency protection.
- Status transition validation in application/domain; no completion unless medical record exists, no patient access outside own records, only authorized doctor creates clinical data.
- Appointment and payment idempotency: unique creator/appointment scoped keys; same key with different payload should be rejected. Use server-calculated payments, exclude failed/mock transactions from real settlement.
- Unique revision version per record/prescription, durable notification scheduling and retry fields, unique token hash. Audit metadata only, no raw sensitive clinical payloads or secrets.
- Restrict deletion of historical business/clinical/payment records; deactivate clinic/accounts; keep historical clinic and price snapshots. Cascade conversation messages when deleting conversation; only delete draft prescription items where allowed.
- Suggested query indexes: Doctor(ClinicId, SpecialtyId), Clinic(Governorate, Area), WorkingSession(DoctorId, Date), Appointment(PatientId, Status), Appointment(WorkingSessionId, Status), Notification(UserId, IsRead), Notification(DeliveryStatus, NextAttemptAt), ChatMessage(ConversationId, CreatedAt), AuditLog(EntityName, EntityId).
- Note: relationship register expresses logical cardinalities; minimum prescription item count and other cross-row conditions need application logic. Identity join and additional framework tables are not included in the 27. Validate actual migration before use.
