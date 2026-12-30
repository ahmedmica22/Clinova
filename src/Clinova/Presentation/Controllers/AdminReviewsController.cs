using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/management/reviews")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class AdminReviewsController(ReviewModerationService moderation) : ControllerBase
{
    [HttpGet]
    public Task<PageResult<ModerationReviewView>> List(CancellationToken ct, [FromQuery] int page = 1) =>
        moderation.ListAsync(User, page, ct);

    [HttpPost("{id:int}/visibility")]
    public async Task<IActionResult> SetVisibility(int id, ReviewVisibilityInput input, CancellationToken ct)
    {
        await moderation.SetVisibilityAsync(User, id, input.Visible, ct);
        return NoContent();
    }
}

public sealed record ReviewVisibilityInput(bool Visible);
