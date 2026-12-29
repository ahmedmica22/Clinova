using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/reviews")]
[Authorize(Policy = "PatientApi")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class PatientReviewsController(ReviewService reviews) : ControllerBase
{
    [HttpPost("appointments/{appointmentId:int}")]
    public async Task<object> Submit(int appointmentId, ReviewInput input, CancellationToken ct) =>
        new { id = await reviews.SubmitAsync(User, appointmentId, input, ct) };
}
