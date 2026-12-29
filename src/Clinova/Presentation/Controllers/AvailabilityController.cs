using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/availability")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class AvailabilityController(SessionService sessions) : ControllerBase
{
    [HttpGet("{doctorId:int}")]
    public Task<IReadOnlyList<SessionView>> Get(int doctorId, [FromQuery] DateOnly date, CancellationToken ct) =>
        sessions.AvailabilityAsync(doctorId, date, ct);
}
