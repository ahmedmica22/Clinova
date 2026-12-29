using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Prescriptions of a medical record, with their earlier versions.
public sealed class PrescriptionService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    private const int MaxItems = 50;

    public async Task<int> AddPrescriptionAsync(ClaimsPrincipal actor, int appointmentId, PrescriptionInput input,
        CancellationToken ct)
    {
        Validate(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var (userId, appointment) = await ClinicalAccess.RequireTreatingDoctorAsync(db, actor, appointmentId, ct);
        var record = await db.MedicalRecords.SingleOrDefaultAsync(r => r.AppointmentId == appointmentId, ct)
            ?? throw new InvalidOperationException("Create the medical record first.");
        var prescription = new Prescription(record.Id, input.GeneralInstructions, clock.GetUtcNow());
        db.Prescriptions.Add(prescription);
        await db.SaveChangesAsync(ct);
        AddItems(db, prescription.Id, input.Items);
        await NotifyPatientAsync(db, appointment, ct);
        db.Audit(userId, "PrescriptionCreated", nameof(Prescription), prescription.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return prescription.Id;
    }

    public async Task UpdatePrescriptionAsync(ClaimsPrincipal actor, int prescriptionId, PrescriptionInput input,
        CancellationToken ct)
    {
        Validate(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var (prescription, appointmentId) = await FindAsync(db, prescriptionId, ct);
        var (userId, _) = await ClinicalAccess.RequireTreatingDoctorAsync(db, actor, appointmentId, ct);
        var version = await db.PrescriptionRevisions.CountAsync(r => r.PrescriptionId == prescriptionId, ct) + 1;
        if (input.ExpectedVersion != version)
            throw new InvalidOperationException("The prescription changed. Read it again before editing.");
        var items = await db.PrescriptionItems.Where(i => i.PrescriptionId == prescriptionId)
            .OrderBy(i => i.Id).ToListAsync(ct);
        var snapshot = JsonSerializer.Serialize(items.Select(PrescriptionItems.ToInput).ToList());
        db.PrescriptionRevisions.Add(new PrescriptionRevision(prescriptionId, version,
            prescription.GeneralInstructions, snapshot, userId, clock.GetUtcNow()));
        prescription.Update(input.GeneralInstructions);
        db.PrescriptionItems.RemoveRange(items);
        AddItems(db, prescriptionId, input.Items);
        db.Audit(userId, "PrescriptionUpdated", nameof(Prescription), prescriptionId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<PrescriptionRevisionView>> PrescriptionHistoryAsync(ClaimsPrincipal actor,
        int prescriptionId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var (_, appointmentId) = await FindAsync(db, prescriptionId, ct);
        await ClinicalAccess.RequireTreatingDoctorAsync(db, actor, appointmentId, ct);
        var revisions = await db.PrescriptionRevisions.AsNoTracking().Where(r => r.PrescriptionId == prescriptionId)
            .OrderBy(r => r.VersionNumber).ToListAsync(ct);
        return revisions.Select(r => new PrescriptionRevisionView(r.VersionNumber, r.GeneralInstructions,
            JsonSerializer.Deserialize<List<ItemInput>>(r.PreviousItemsSnapshot) ?? [], r.ChangedAt)).ToList();
    }

    private static async Task<(Prescription Prescription, int AppointmentId)> FindAsync(IClinovaDbContext db,
        int prescriptionId, CancellationToken ct)
    {
        var prescription = await db.Prescriptions.SingleOrDefaultAsync(p => p.Id == prescriptionId, ct)
            ?? throw new KeyNotFoundException();
        var appointmentId = await db.MedicalRecords.Where(r => r.Id == prescription.MedicalRecordId)
            .Select(r => r.AppointmentId).SingleAsync(ct);
        return (prescription, appointmentId);
    }

    // The notification carries no clinical content.
    private async Task NotifyPatientAsync(IClinovaDbContext db, Appointment appointment, CancellationToken ct)
    {
        var patientUser = await db.Patients.Where(p => p.Id == appointment.PatientId)
            .Select(p => p.UserId).SingleAsync(ct);
        db.Notifications.Add(new Notification(patientUser, appointment.Id, "Prescription available",
            "A prescription is available in your visit history.", NotificationType.PrescriptionAvailable, false,
            clock.GetUtcNow(), null, null, DeliveryStatus.NotRequired, 0, null, null));
    }

    private static void AddItems(IClinovaDbContext db, int prescriptionId, IReadOnlyList<ItemInput> items) =>
        db.PrescriptionItems.AddRange(items.Select(i => new PrescriptionItem(prescriptionId, i.MedicationName,
            i.Dosage, i.Frequency, i.Duration, i.Instructions)));

    private static void Validate(PrescriptionInput input)
    {
        if (input.Items is null || input.Items.Count is < 1 or > MaxItems)
            throw new ArgumentException($"A prescription needs between 1 and {MaxItems} items.");
        TextRules.Limit(TextRules.LongText, input.GeneralInstructions);
        foreach (var item in input.Items)
        {
            if (item is null) throw new ArgumentException("Empty prescription item.");
            TextRules.Require(item.MedicationName, TextRules.ShortText);
            TextRules.Require(item.Dosage, TextRules.ShortText);
            TextRules.Require(item.Frequency, TextRules.ShortText);
            TextRules.Require(item.Duration, TextRules.ShortText);
            TextRules.Limit(TextRules.LongText, item.Instructions);
        }
    }
}
