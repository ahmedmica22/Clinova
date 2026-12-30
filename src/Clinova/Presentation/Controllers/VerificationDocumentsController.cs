using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// Protected documents, shown in the browser; the service decides who may read each one.
[ApiController]
[Route("api/catalog/documents")]
[Authorize(Policy = "Management")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class VerificationDocumentsController(DoctorFileService files) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var (content, type) = await files.OpenDocumentAsync(User, id, ct);
        Response.Headers.CacheControl = "no-store";
        var extension = type switch { "application/pdf" => ".pdf", "image/png" => ".png", _ => ".jpg" };
        Response.Headers.ContentDisposition = "inline; filename=verification" + extension;
        return File(content, type);
    }
}
