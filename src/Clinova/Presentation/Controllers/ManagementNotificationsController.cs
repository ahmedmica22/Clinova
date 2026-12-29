using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/management/notifications")]
[Authorize(Policy = "Management")]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class ManagementNotificationsController(NotificationService notifications) : ControllerBase
{
    [HttpGet]
    public Task<NotificationPage> List(CancellationToken ct, [FromQuery] int page = 1) =>
        notifications.ListAsync(User, page, ct);

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> Read(int id, CancellationToken ct)
    {
        await notifications.MarkReadAsync(User, id, ct);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(User, ct);
        return NoContent();
    }
}
