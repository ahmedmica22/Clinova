using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Clinova.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// The signed-in doctor's own profile and verification request.
[ApiController]
[Route("api/catalog/doctor")]
[Authorize(Roles = Roles.Doctor)]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class DoctorProfileController(
    DoctorProfileService profiles, DoctorFileService files, ProfilePhotoService photos) : ControllerBase
{
    [HttpGet("review")]
    public Task<DoctorReviewItem> OwnReview(CancellationToken ct) => profiles.GetOwnReviewAsync(User, ct);

    [HttpPut("profile")]
    public async Task<IActionResult> Update(DoctorDetails input, CancellationToken ct)
    {
        await profiles.UpdateDoctorAsync(User, input, ct);
        return NoContent();
    }

    [HttpPost("clinic")]
    public async Task<IActionResult> SelectClinic(ClinicSelection input, CancellationToken ct)
    {
        await profiles.SelectClinicAsync(User, input.ClinicId, ct);
        return NoContent();
    }

    [HttpPost("photo")]
    [RequestSizeLimit(UploadLimits.Photo + UploadLimits.FormOverhead)]
    public async Task<IActionResult> UploadPhoto(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        await photos.UploadAsync(User, stream, ct);
        return NoContent();
    }

    [HttpPost("documents")]
    [RequestSizeLimit(UploadLimits.Document + UploadLimits.FormOverhead)]
    public async Task<IActionResult> UploadDocument(
        [FromForm] VerificationDocumentType type, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        await files.UploadDocumentAsync(User, type, stream, ct);
        return NoContent();
    }

    [HttpPost("submit")]
    public async Task<IActionResult> Submit(CancellationToken ct)
    {
        await profiles.SubmitReviewAsync(User, ct);
        return NoContent();
    }
}
