using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/devices")]
[Authorize(Policy = "PatientApi")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class PatientDevicesController(DeviceService devices) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Register(DeviceInput input, CancellationToken ct)
    {
        await devices.RegisterAsync(User, input, ct);
        return NoContent();
    }

    [HttpPost("remove")]
    public async Task<IActionResult> Remove(DeviceRemovalInput input, CancellationToken ct)
    {
        await devices.RemoveAsync(User, input.Token, ct);
        return NoContent();
    }
}
