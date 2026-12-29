using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Record lists for patients and for the doctors they have booked.
public sealed class RecordReadingService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    private const int PageSize = 50;

    // Patients see their records once the visit is completed.
    public async Task<IReadOnlyList<RecordView>> OwnRecordsAsync(ClaimsPrincipal actor, int page,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Patient", ct);
        var patientId = await db.Patients.Where(p => p.UserId == userId).Select(p => p.Id).SingleAsync(ct);
        return await LoadAsync(db, patientId, null, page, ct);
    }

    // Approved rule: a doctor the patient has a booking with may read all of that patient's records.
    public async Task<IReadOnlyList<RecordView>> PatientRecordsAsync(ClaimsPrincipal actor, int patientId, int page,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var (userId, doctorId) = await ClinicalAccess.RequireApprovedDoctorAsync(db, actor, ct);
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

    // The treating doctor's working copy of one visit, including an unfinished draft.
    public async Task<RecordView?> ForVisitAsync(ClaimsPrincipal actor, int appointmentId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var (_, doctorId) = await ClinicalAccess.RequireApprovedDoctorAsync(db, actor, ct);
        var appointment = await db.Appointments.SingleOrDefaultAsync(a => a.Id == appointmentId, ct)
            ?? throw new KeyNotFoundException();
        if (!await db.WorkingSessions.AnyAsync(s => s.Id == appointment.WorkingSessionId && s.DoctorId == doctorId, ct))
            throw new UnauthorizedAccessException();
        var records = await LoadAsync(db, appointment.PatientId, doctorId, 1, ct, appointmentId);
        return records.SingleOrDefault();
    }

    private sealed record RecordRow(MedicalRecord Record, int DoctorId, string Doctor, DateOnly Date, int Version);

    // Completed records, plus the reading doctor's own drafts.
    private static async Task<IReadOnlyList<RecordView>> LoadAsync(IClinovaDbContext db, int patientId,
        int? readingDoctorId, int page, CancellationToken ct, int? appointmentId = null)
    {
        if (page is < 1 or > 10000) throw new ArgumentException("Invalid page.");
        var rows = await (from record in db.MedicalRecords.AsNoTracking()
            join a in db.Appointments on record.AppointmentId equals a.Id
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            join d in db.Doctors on s.DoctorId equals d.Id
            join u in db.UserAccounts on d.UserId equals u.Id
            where a.PatientId == patientId && (appointmentId == null || a.Id == appointmentId) &&
                  (a.Status == AppointmentStatus.Completed || readingDoctorId != null && s.DoctorId == readingDoctorId)
            orderby s.Date descending, record.Id descending
            select new RecordRow(record, s.DoctorId, u.FirstName + " " + u.LastName, s.Date,
                db.MedicalRecordRevisions.Count(r => r.MedicalRecordId == record.Id) + 1))
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        var prescriptions = await LoadPrescriptionsAsync(db, rows.Select(r => r.Record.Id).ToArray(), ct);
        return rows.Select(r => ToView(r, prescriptions[r.Record.Id].ToList())).ToList();
    }

    // Prescriptions of the given records, grouped by record.
    private static async Task<ILookup<int, PrescriptionView>> LoadPrescriptionsAsync(IClinovaDbContext db,
        int[] recordIds, CancellationToken ct)
    {
        var prescriptions = await db.Prescriptions.AsNoTracking()
            .Where(p => recordIds.Contains(p.MedicalRecordId)).OrderBy(p => p.Id)
            .Select(p => new
            {
                Prescription = p,
                Version = db.PrescriptionRevisions.Count(r => r.PrescriptionId == p.Id) + 1
            }).ToListAsync(ct);
        var prescriptionIds = prescriptions.Select(p => p.Prescription.Id).ToArray();
        var items = (await db.PrescriptionItems.AsNoTracking()
                .Where(i => prescriptionIds.Contains(i.PrescriptionId)).OrderBy(i => i.Id).ToListAsync(ct))
            .ToLookup(i => i.PrescriptionId, PrescriptionItems.ToInput);
        return prescriptions.ToLookup(p => p.Prescription.MedicalRecordId,
            p => new PrescriptionView(p.Prescription.Id, p.Version, p.Prescription.GeneralInstructions,
                p.Prescription.CreatedAt, items[p.Prescription.Id].ToList()));
    }

    private static RecordView ToView(RecordRow row, IReadOnlyList<PrescriptionView> prescriptions)
    {
        var record = row.Record;
        return new(record.Id, record.AppointmentId, row.DoctorId, row.Doctor, row.Date, row.Version,
            record.Symptoms, record.Diagnosis, record.ClinicalNotes, record.TreatmentPlan,
            record.FollowUpRecommendations, record.PatientSummary, record.CreatedAt, record.UpdatedAt,
            prescriptions);
    }
}
