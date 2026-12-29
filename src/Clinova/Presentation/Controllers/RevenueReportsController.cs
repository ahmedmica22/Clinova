using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/management/reports/revenue")]
[Authorize(Policy = "Management")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class RevenueReportsController(RevenueReportService reports) : ControllerBase
{
    [HttpGet]
    public Task<RevenueView> Get([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct) =>
        reports.GetAsync(User, from, to, ct);
}
