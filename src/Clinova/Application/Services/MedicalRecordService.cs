using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// ExpectedVersion is null when creating and the version last read when updating.
public sealed record RecordInput(string Symptoms, string Diagnosis, string? ClinicalNotes,
    string? TreatmentPlan, string? FollowUpRecommendations, string? PatientSummary, int? ExpectedVersion);
public sealed record ItemInput(string MedicationName, string Dosage, string Frequency,
    string Duration, string? Instructions);
public sealed record PrescriptionInput(string? GeneralInstructions, IReadOnlyList<ItemInput> Items, int? ExpectedVersion);
public sealed record PrescriptionView(int Id, int Version, string? GeneralInstructions,
    DateTimeOffset CreatedAt, IReadOnlyList<ItemInput> Items);
public sealed record RecordView(int Id, int AppointmentId, int DoctorId, string Doctor, DateOnly VisitDate,
    int Version, string Symptoms, string Diagnosis, string? ClinicalNotes, string? TreatmentPlan,
    string? FollowUpRecommendations, string? PatientSummary, DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt, IReadOnlyList<PrescriptionView> Prescriptions);
public sealed record RecordRevisionView(int Version, string Symptoms, string Diagnosis, string? ClinicalNotes,
    string? TreatmentPlan, string? FollowUpRecommendations, string? PatientSummary, DateTimeOffset ChangedAt);
public sealed record PrescriptionRevisionView(int Version, string? GeneralInstructions,
    IReadOnlyList<ItemInput> Items, DateTimeOffset ChangedAt);

public sealed class MedicalRecordService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    private const int TextLimit = 4000;
    private const int ItemLimit = 450;
    private const int PageSize = 50;

    public async Task<int> SaveRecordAsync(ClaimsPrincipal actor, int appointmentId, RecordInput input, CancellationToken ct)
    {
        Require(input.Symptoms, TextLimit);
        Require(input.Diagnosis, TextLimit);
        Limit(TextLimit, input.ClinicalNotes, input.TreatmentPlan, input.FollowUpRecommendations, input.PatientSummary);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var (userId, _) = await TreatingDoctorAsync(db, actor, appointmentId, ct);
        var record = await db.MedicalRecords.SingleOrDefaultAsync(r => r.AppointmentId == appointmentId, ct);
        var now = clock.GetUtcNow();
        if (record is null)
        {
            if (input.ExpectedVersion is not null) throw new InvalidOperationException("The record does not exist yet.");
            record = new MedicalRecord(appointmentId, input.Symptoms, input.Diagnosis, input.ClinicalNotes,
                input.TreatmentPlan, input.FollowUpRecommendations, input.PatientSummary, now, null);
            db.MedicalRecords.Add(record);
            await db.SaveChangesAsync(ct);
            db.Audit(userId, "MedicalRecordCreated", nameof(MedicalRecord), record.Id, now);
        }
        else
        {
            var version = await db.MedicalRecordRevisions.CountAsync(r => r.MedicalRecordId == record.Id, ct) + 1;
            if (input.ExpectedVersion != version)
                throw new InvalidOperationException("The record changed. Read it again before editing.");
            db.MedicalRecordRevisions.Add(new MedicalRecordRevision(record.Id, version, record.Symptoms,
                record.Diagnosis, record.ClinicalNotes, record.TreatmentPlan, record.FollowUpRecommendations,
                record.PatientSummary, userId, now));
            record.Update(input.Symptoms, input.Diagnosis, input.ClinicalNotes, input.TreatmentPlan,
                input.FollowUpRecommendations, input.PatientSummary, now);
            db.Audit(userId, "MedicalRecordUpdated", nameof(MedicalRecord), record.Id, now);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return record.Id;
    }

    public async Task<int> AddPrescriptionAsync(ClaimsPrincipal actor, int appointmentId, PrescriptionInput input, CancellationToken ct)
    {
        Validate(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var (userId, appointment) = await TreatingDoctorAsync(db, actor, appointmentId, ct);
        var record = await db.MedicalRecords.SingleOrDefaultAsync(r => r.AppointmentId == appointmentId, ct)
            ?? throw new InvalidOperationException("Create the medical record first.");
        var prescription = new Prescription(record.Id, input.GeneralInstructions, clock.GetUtcNow());
        db.Prescriptions.Add(prescription);
        await db.SaveChangesAsync(ct);
        AddItems(db, prescription.Id, input.Items);
        var patientUser = await db.Patients.Where(p => p.Id == appointment.PatientId).Select(p => p.UserId).SingleAsync(ct);
        // The notification carries no clinical content.
        db.Notifications.Add(new Notification(patientUser, appointment.Id, "Prescription available",
            "A prescription is available in your visit history.", NotificationType.PrescriptionAvailable, false,
            clock.GetUtcNow(), null, null, DeliveryStatus.NotRequired, 0, null, null));
        db.Audit(userId, "PrescriptionCreated", nameof(Prescription), prescription.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return prescription.Id;
    }

    public async Task UpdatePrescriptionAsync(ClaimsPrincipal actor, int prescriptionId, PrescriptionInput input, CancellationToken ct)
    {
        Validate(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var prescription = await db.Prescriptions.SingleOrDefaultAsync(p => p.Id == prescriptionId, ct)
            ?? throw new KeyNotFoundException();
        var appointmentId = await db.MedicalRecords.Where(r => r.Id == prescription.MedicalRecordId)
            .Select(r => r.AppointmentId).SingleAsync(ct);
        var (userId, _) = await TreatingDoctorAsync(db, actor, appointmentId, ct);
        var version = await db.PrescriptionRevisions.CountAsync(r => r.PrescriptionId == prescriptionId, ct) + 1;
        if (input.ExpectedVersion != version)
            throw new InvalidOperationException("The prescription changed. Read it again before editing.");
        var items = await db.PrescriptionItems.Where(i => i.PrescriptionId == prescriptionId).OrderBy(i => i.Id).ToListAsync(ct);
        var snapshot = JsonSerializer.Serialize(items.Select(ToInput).ToList());
        db.PrescriptionRevisions.Add(new PrescriptionRevision(prescriptionId, version,
            prescription.GeneralInstructions, snapshot, userId, clock.GetUtcNow()));
        prescription.Update(input.GeneralInstructions);
        db.PrescriptionItems.RemoveRange(items);
        AddItems(db, prescriptionId, input.Items);
        db.Audit(userId, "PrescriptionUpdated", nameof(Prescription), prescriptionId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    // Patients see their records once the visit is completed.
    public async Task<IReadOnlyList<RecordView>> OwnRecordsAsync(ClaimsPrincipal actor, int page, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Patient", ct);
        var patientId = await db.Patients.Where(p => p.UserId == userId).Select(p => p.Id).SingleAsync(ct);
        return await LoadAsync(db, patientId, null, page, ct);
    }

    // Approved rule: a doctor the patient has a booking with may read all of that patient's records.
    public async Task<IReadOnlyList<RecordView>> PatientRecordsAsync(ClaimsPrincipal actor, int patientId, int page, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var (userId, doctorId) = await DoctorAsync(db, actor, ct);
        var related = await (from a in db.Appointments
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            where a.PatientId == patientId && s.DoctorId == doctorId &&
                  !Appointment.ReleasedStatuses.Contains(a.Status)
            select a.Id).AnyAsync(ct);
        if (!related) throw new UnauthorizedAccessException();
        var records = await LoadAsync(db, patientId, doctorId, page, ct);
        db.Audit(userId, "PatientRecordsViewed", nameof(Patient), patientId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return records;
    }

    public async Task<IReadOnlyList<RecordRevisionView>> RecordHistoryAsync(ClaimsPrincipal actor, int appointmentId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await TreatingDoctorAsync(db, actor, appointmentId, ct);
        return await (from revision in db.MedicalRecordRevisions.AsNoTracking()
            join record in db.MedicalRecords on revision.MedicalRecordId equals record.Id
            where record.AppointmentId == appointmentId
            orderby revision.VersionNumber
            select new RecordRevisionView(revision.VersionNumber, revision.Symptoms, revision.Diagnosis,
                revision.ClinicalNotes, revision.TreatmentPlan, revision.FollowUpRecommendations,
                revision.PatientSummary, revision.ChangedAt)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PrescriptionRevisionView>> PrescriptionHistoryAsync(ClaimsPrincipal actor, int prescriptionId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var appointmentId = await (from p in db.Prescriptions
            join r in db.MedicalRecords on p.MedicalRecordId equals r.Id
            where p.Id == prescriptionId
            select (int?)r.AppointmentId).SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
        await TreatingDoctorAsync(db, actor, appointmentId, ct);
        var revisions = await db.PrescriptionRevisions.AsNoTracking().Where(r => r.PrescriptionId == prescriptionId)
            .OrderBy(r => r.VersionNumber).ToListAsync(ct);
        return revisions.Select(r => new PrescriptionRevisionView(r.VersionNumber, r.GeneralInstructions,
            JsonSerializer.Deserialize<List<ItemInput>>(r.PreviousItemsSnapshot) ?? [], r.ChangedAt)).ToList();
    }

    // Completed records, plus the reading doctor's own drafts.
    private static async Task<IReadOnlyList<RecordView>> LoadAsync(IClinovaDbContext db, int patientId,
        int? readingDoctorId, int page, CancellationToken ct)
    {
        if (page is < 1 or > 10000) throw new ArgumentException("Invalid page.");
        var rows = await (from record in db.MedicalRecords.AsNoTracking()
            join a in db.Appointments on record.AppointmentId equals a.Id
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            join d in db.Doctors on s.DoctorId equals d.Id
            join u in db.UserAccounts on d.UserId equals u.Id
            where a.PatientId == patientId &&
                  (a.Status == AppointmentStatus.Completed || readingDoctorId != null && s.DoctorId == readingDoctorId)
            orderby s.Date descending, record.Id descending
            select new
            {
                Record = record, s.DoctorId, Doctor = u.FirstName + " " + u.LastName, s.Date,
                Version = db.MedicalRecordRevisions.Count(r => r.MedicalRecordId == record.Id) + 1
            }).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        var recordIds = rows.Select(r => r.Record.Id).ToArray();
        var prescriptions = await db.Prescriptions.AsNoTracking().Where(p => recordIds.Contains(p.MedicalRecordId))
            .Select(p => new
            {
                Prescription = p,
                Version = db.PrescriptionRevisions.Count(r => r.PrescriptionId == p.Id) + 1
            }).ToListAsync(ct);
        var prescriptionIds = prescriptions.Select(p => p.Prescription.Id).ToArray();
        var items = await db.PrescriptionItems.AsNoTracking().Where(i => prescriptionIds.Contains(i.PrescriptionId))
            .OrderBy(i => i.Id).ToListAsync(ct);
        return rows.Select(r => new RecordView(r.Record.Id, r.Record.AppointmentId, r.DoctorId, r.Doctor, r.Date,
            r.Version, r.Record.Symptoms, r.Record.Diagnosis, r.Record.ClinicalNotes, r.Record.TreatmentPlan,
            r.Record.FollowUpRecommendations, r.Record.PatientSummary, r.Record.CreatedAt, r.Record.UpdatedAt,
            prescriptions.Where(p => p.Prescription.MedicalRecordId == r.Record.Id).OrderBy(p => p.Prescription.Id)
                .Select(p => new PrescriptionView(p.Prescription.Id, p.Version, p.Prescription.GeneralInstructions,
                    p.Prescription.CreatedAt, items.Where(i => i.PrescriptionId == p.Prescription.Id)
                        .Select(ToInput).ToList())).ToList())).ToList();
    }

    private static async Task<(string UserId, int DoctorId)> DoctorAsync(IClinovaDbContext db,
        ClaimsPrincipal actor, CancellationToken ct)
    {
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
        var doctorId = await db.Doctors.Where(d => d.UserId == userId && d.VerificationStatus == DoctorVerificationStatus.Approved)
            .Select(d => (int?)d.Id).SingleOrDefaultAsync(ct) ?? throw new UnauthorizedAccessException();
        return (userId, doctorId);
    }

    // Clinical writes belong to the session's doctor, during or after the consultation.
    private static async Task<(string UserId, Appointment Appointment)> TreatingDoctorAsync(IClinovaDbContext db,
        ClaimsPrincipal actor, int appointmentId, CancellationToken ct)
    {
        var (userId, doctorId) = await DoctorAsync(db, actor, ct);
        var appointment = await db.Appointments.SingleOrDefaultAsync(a => a.Id == appointmentId, ct)
            ?? throw new KeyNotFoundException();
        if (!await db.WorkingSessions.AnyAsync(s => s.Id == appointment.WorkingSessionId && s.DoctorId == doctorId, ct))
            throw new UnauthorizedAccessException();
        if (appointment.Status is not (AppointmentStatus.InConsultation or AppointmentStatus.Completed))
            throw new InvalidOperationException("Start the consultation before writing clinical information.");
        return (userId, appointment);
    }

    private static void AddItems(IClinovaDbContext db, int prescriptionId, IReadOnlyList<ItemInput> items) =>
        db.PrescriptionItems.AddRange(items.Select(i => new PrescriptionItem(prescriptionId, i.MedicationName,
            i.Dosage, i.Frequency, i.Duration, i.Instructions)));

    private static ItemInput ToInput(PrescriptionItem i) =>
        new(i.MedicationName, i.Dosage, i.Frequency, i.Duration, i.Instructions);

    private static void Validate(PrescriptionInput input)
    {
        if (input.Items is null || input.Items.Count is < 1 or > 50)
            throw new ArgumentException("A prescription needs between 1 and 50 items.");
        Limit(TextLimit, input.GeneralInstructions);
        foreach (var item in input.Items)
        {
            if (item is null) throw new ArgumentException("Empty prescription item.");
            Require(item.MedicationName, ItemLimit);
            Require(item.Dosage, ItemLimit);
            Require(item.Frequency, ItemLimit);
            Require(item.Duration, ItemLimit);
            Limit(TextLimit, item.Instructions);
        }
    }

    private static void Require(string? value, int limit)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > limit)
            throw new ArgumentException("A required field is missing or too long.");
    }

    private static void Limit(int limit, params string?[] values)
    {
        if (values.Any(v => v?.Length > limit)) throw new ArgumentException("A field is too long.");
    }
}
