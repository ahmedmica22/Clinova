using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Writing a visit's medical record and reading its earlier versions.
public sealed class MedicalRecordService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    public async Task<int> SaveRecordAsync(ClaimsPrincipal actor, int appointmentId, RecordInput input,
        CancellationToken ct)
    {
        Validate(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var (userId, _) = await ClinicalAccess.RequireTreatingDoctorAsync(db, actor, appointmentId, ct);
        var record = await db.MedicalRecords.SingleOrDefaultAsync(r => r.AppointmentId == appointmentId, ct);
        record = record is null
            ? await CreateAsync(db, userId, appointmentId, input, ct)
            : await ReviseAsync(db, userId, record, input, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return record.Id;
    }

    public async Task<IReadOnlyList<RecordRevisionView>> RecordHistoryAsync(ClaimsPrincipal actor, int appointmentId,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await ClinicalAccess.RequireTreatingDoctorAsync(db, actor, appointmentId, ct);
        return await (from revision in db.MedicalRecordRevisions.AsNoTracking()
            join record in db.MedicalRecords on revision.MedicalRecordId equals record.Id
            where record.AppointmentId == appointmentId
            orderby revision.VersionNumber
            select new RecordRevisionView(revision.VersionNumber, revision.Symptoms, revision.Diagnosis,
                revision.ClinicalNotes, revision.TreatmentPlan, revision.FollowUpRecommendations,
                revision.PatientSummary, revision.ChangedAt)).ToListAsync(ct);
    }

    private async Task<MedicalRecord> CreateAsync(IClinovaDbContext db, string userId, int appointmentId,
        RecordInput input, CancellationToken ct)
    {
        if (input.ExpectedVersion is not null) throw new InvalidOperationException("The record does not exist yet.");
        var now = clock.GetUtcNow();
        var record = new MedicalRecord(appointmentId, input.Symptoms, input.Diagnosis, input.ClinicalNotes,
            input.TreatmentPlan, input.FollowUpRecommendations, input.PatientSummary, now, null);
        db.MedicalRecords.Add(record);
        await db.SaveChangesAsync(ct);
        db.Audit(userId, "MedicalRecordCreated", nameof(MedicalRecord), record.Id, now);
        return record;
    }

    // The previous values are kept as a numbered revision before the record changes.
    private async Task<MedicalRecord> ReviseAsync(IClinovaDbContext db, string userId, MedicalRecord record,
        RecordInput input, CancellationToken ct)
    {
        var version = await db.MedicalRecordRevisions.CountAsync(r => r.MedicalRecordId == record.Id, ct) + 1;
        if (input.ExpectedVersion != version)
            throw new InvalidOperationException("The record changed. Read it again before editing.");
        var now = clock.GetUtcNow();
        db.MedicalRecordRevisions.Add(new MedicalRecordRevision(record.Id, version, record.Symptoms,
            record.Diagnosis, record.ClinicalNotes, record.TreatmentPlan, record.FollowUpRecommendations,
            record.PatientSummary, userId, now));
        record.Update(input.Symptoms, input.Diagnosis, input.ClinicalNotes, input.TreatmentPlan,
            input.FollowUpRecommendations, input.PatientSummary, now);
        db.Audit(userId, "MedicalRecordUpdated", nameof(MedicalRecord), record.Id, now);
        return record;
    }

    private static void Validate(RecordInput input)
    {
        TextRules.Require(input.Symptoms, TextRules.LongText);
        TextRules.Require(input.Diagnosis, TextRules.LongText);
        TextRules.Limit(TextRules.LongText, input.ClinicalNotes, input.TreatmentPlan,
            input.FollowUpRecommendations, input.PatientSummary);
    }
}
