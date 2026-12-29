using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/records")]
[Authorize(Policy = "PatientApi")]
[TypeFilter(typeof(ApiExceptionFilter))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PatientRecordsController(RecordReadingService records) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<RecordView>> List(CancellationToken ct, [FromQuery] int page = 1) =>
        records.OwnRecordsAsync(User, page, ct);
}
