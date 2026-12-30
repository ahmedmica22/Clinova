using Clinova.Application.Common;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// The signed-in patient's own photo, for the mobile app.
[ApiController]
[Route("api/patient/account/photo")]
[Authorize(Policy = "PatientApi")]
[TypeFilter(typeof(ApiExceptionFilter))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PatientPhotoController(ProfilePhotoService photos) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        this.Photo(await photos.OpenOwnAsync(User, ct));

    [HttpPost]
    [RequestSizeLimit(UploadLimits.Photo + UploadLimits.FormOverhead)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        await photos.UploadAsync(User, stream, ct);
        return NoContent();
    }
}
