using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/management/records")]
[Authorize(Roles = "Doctor")]
[TypeFilter(typeof(CatalogExceptionFilter))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ManagementRecordsController(MedicalRecordService records) : ControllerBase
{
    [HttpGet("patients/{patientId:int}")]
    public Task<IReadOnlyList<RecordView>> Patient(int patientId, CancellationToken ct, [FromQuery] int page = 1) =>
        records.PatientRecordsAsync(User, patientId, page, ct);

    [HttpPut("appointments/{appointmentId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<object> Save(int appointmentId, RecordInput input, CancellationToken ct) =>
        new { id = await records.SaveRecordAsync(User, appointmentId, input, ct) };

    [HttpGet("appointments/{appointmentId:int}/history")]
    public Task<IReadOnlyList<RecordRevisionView>> History(int appointmentId, CancellationToken ct) =>
        records.RecordHistoryAsync(User, appointmentId, ct);

    [HttpPost("appointments/{appointmentId:int}/prescriptions")]
    [ValidateAntiForgeryToken]
    public async Task<object> AddPrescription(int appointmentId, PrescriptionInput input, CancellationToken ct) =>
        new { id = await records.AddPrescriptionAsync(User, appointmentId, input, ct) };

    [HttpPut("prescriptions/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePrescription(int id, PrescriptionInput input, CancellationToken ct)
    {
        await records.UpdatePrescriptionAsync(User, id, input, ct);
        return NoContent();
    }

    [HttpGet("prescriptions/{id:int}/history")]
    public Task<IReadOnlyList<PrescriptionRevisionView>> PrescriptionHistory(int id, CancellationToken ct) =>
        records.PrescriptionHistoryAsync(User, id, ct);
}

[ApiController]
[Route("api/patient/records")]
[Authorize(Policy = "PatientApi")]
[TypeFilter(typeof(CatalogExceptionFilter))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PatientRecordsController(MedicalRecordService records) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<RecordView>> List(CancellationToken ct, [FromQuery] int page = 1) =>
        records.OwnRecordsAsync(User, page, ct);
}
