using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/management/records")]
[Authorize(Roles = Roles.Doctor)]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ManagementRecordsController(
    MedicalRecordService records, PrescriptionService prescriptions, RecordReadingService reading) : ControllerBase
{
    [HttpGet("patients/{patientId:int}")]
    public Task<IReadOnlyList<RecordView>> Patient(int patientId, CancellationToken ct, [FromQuery] int page = 1) =>
        reading.PatientRecordsAsync(User, patientId, page, ct);

    [HttpPut("appointments/{appointmentId:int}")]
    public async Task<object> Save(int appointmentId, RecordInput input, CancellationToken ct) =>
        new { id = await records.SaveRecordAsync(User, appointmentId, input, ct) };

    [HttpGet("appointments/{appointmentId:int}/history")]
    public Task<IReadOnlyList<RecordRevisionView>> History(int appointmentId, CancellationToken ct) =>
        records.RecordHistoryAsync(User, appointmentId, ct);

    [HttpPost("appointments/{appointmentId:int}/prescriptions")]
    public async Task<object> AddPrescription(int appointmentId, PrescriptionInput input, CancellationToken ct) =>
        new { id = await prescriptions.AddPrescriptionAsync(User, appointmentId, input, ct) };

    [HttpPut("prescriptions/{id:int}")]
    public async Task<IActionResult> UpdatePrescription(int id, PrescriptionInput input, CancellationToken ct)
    {
        await prescriptions.UpdatePrescriptionAsync(User, id, input, ct);
        return NoContent();
    }

    [HttpGet("prescriptions/{id:int}/history")]
    public Task<IReadOnlyList<PrescriptionRevisionView>> PrescriptionHistory(int id, CancellationToken ct) =>
        prescriptions.PrescriptionHistoryAsync(User, id, ct);
}
