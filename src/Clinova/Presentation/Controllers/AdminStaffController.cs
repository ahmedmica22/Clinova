using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/catalog")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class AdminStaffController(StaffService staff) : ControllerBase
{
    [HttpGet("admin/users")]
    public Task<PageResult<UserSummary>> Users(CancellationToken ct, [FromQuery] string? role,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        staff.ListUsersAsync(User, role, page, pageSize, ct);

    [HttpPost("receptionists/{id:int}/clinic")]
    public async Task<IActionResult> AssignReceptionist(int id, ClinicSelection input, CancellationToken ct)
    {
        await staff.AssignReceptionistAsync(User, id, input.ClinicId, ct);
        return NoContent();
    }
}
