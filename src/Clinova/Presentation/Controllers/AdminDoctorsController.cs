using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/catalog/doctors")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class AdminDoctorsController(DoctorApprovalService approvals) : ControllerBase
{
    [HttpGet("review-queue")]
    public Task<IReadOnlyList<DoctorReviewItem>> ReviewQueue(CancellationToken ct) =>
        approvals.GetReviewQueueAsync(User, ct);

    [HttpPost("{id:int}/review")]
    public async Task<IActionResult> Review(int id, DoctorReviewInput input, CancellationToken ct)
    {
        await approvals.ReviewDoctorAsync(User, id, input.Approved, input.ClinicId, input.Reason, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/clinic")]
    public async Task<IActionResult> AssignClinic(int id, ClinicSelection input, CancellationToken ct)
    {
        await approvals.AssignClinicAsync(User, id, input.ClinicId, ct);
        return NoContent();
    }
}

public sealed record DoctorReviewInput(bool Approved, int? ClinicId, string? Reason);
public sealed record ClinicSelection(int ClinicId);
