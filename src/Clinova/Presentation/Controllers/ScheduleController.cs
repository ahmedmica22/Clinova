using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// The doctor's weekly schedule, exceptions and working sessions.
[ApiController]
[Route("api/management/scheduling")]
[Authorize(Roles = Roles.Doctor)]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class ScheduleController(ScheduleService schedules, SessionService sessions) : ControllerBase
{
    [HttpGet("schedule")]
    public Task<OwnScheduleView> Schedule(CancellationToken ct) => schedules.OwnScheduleAsync(User, ct);

    [HttpPost("schedule")]
    public async Task<object> AddSchedule(ScheduleInput input, CancellationToken ct) =>
        new { id = await schedules.AddScheduleAsync(User, input, ct) };

    [HttpPost("schedule/{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
    {
        await schedules.DeactivateScheduleAsync(User, id, ct);
        return NoContent();
    }

    [HttpPost("exceptions")]
    public async Task<object> AddException(ExceptionInput input, CancellationToken ct) =>
        new { id = await schedules.AddExceptionAsync(User, input, ct) };

    [HttpPost("sessions")]
    public async Task<object> CreateSession(SessionInput input, CancellationToken ct) =>
        new { id = await sessions.CreateSessionAsync(User, input, ct) };

    [HttpPost("sessions/{id:int}/close")]
    public async Task<IActionResult> CloseSession(int id, CancellationToken ct)
    {
        await sessions.CloseSessionAsync(User, id, ct);
        return NoContent();
    }
}
