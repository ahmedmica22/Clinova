using Clinova.Application.Services;
using Clinova.Domain.Enums;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[TypeFilter(typeof(ApiExceptionFilter))]
[Route("api/catalog")]
public sealed class ClinicCatalogController(
    DoctorSearchService search, DoctorProfileService profiles, ClinicAdministrationService administration) : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpGet("admin")]
    public Task<AdminCatalogView> AdminCatalog(CancellationToken ct) => administration.GetAdminCatalogAsync(User, ct);

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPost("receptionists/{id:int}/clinic")]
    public async Task<IActionResult> AssignReceptionist(int id, ClinicSelection input, CancellationToken ct)
    {
        await administration.AssignReceptionistAsync(User, id, input.ClinicId, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/users")]
    public Task<PageResult<UserSummary>> Users(CancellationToken ct, [FromQuery] string? role,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        administration.ListUsersAsync(User, role, page, pageSize, ct);

    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2 * 1024 * 1024 + 65536)]
    [HttpPost("doctor/photo")]
    public async Task<IActionResult> UploadPhoto(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        await profiles.UploadPhotoAsync(User, stream, ct);
        return NoContent();
    }

    [HttpGet("doctors/{id:int}/photo")]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
    {
        var (content, type) = await profiles.OpenPhotoAsync(id, ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(content, type);
    }

    [HttpGet("clinics")]
    public Task<IReadOnlyList<ClinicOption>> Clinics(CancellationToken ct) => search.GetClinicsAsync(ct);

    [HttpGet("specialties")]
    public Task<IReadOnlyList<ClinicOption>> Specialties(CancellationToken ct) => search.GetSpecialtiesAsync(ct);

    [HttpGet("doctors")]
    public Task<PageResult<DoctorResult>> Doctors(CancellationToken ct, [FromQuery] string? name,
        [FromQuery] int? specialtyId, [FromQuery] string? governorate, [FromQuery] string? area,
        [FromQuery] int? clinicId, [FromQuery] decimal? maxFee, [FromQuery] double? minRating,
        [FromQuery] bool availableOnly = false, [FromQuery] string sort = "fee",
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        search.SearchAsync(new DoctorSearch(name, specialtyId, governorate, area, clinicId,
            maxFee, minRating, availableOnly, sort, page, pageSize), ct);

    [Authorize(Policy = "Management")]
    [HttpGet("antiforgery")]
    public object Antiforgery([FromServices] IAntiforgery antiforgery) =>
        new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken };

    [Authorize(Roles = "Admin")]
    [HttpGet("doctors/review-queue")]
    public Task<IReadOnlyList<DoctorReviewItem>> ReviewQueue(CancellationToken ct) =>
        administration.GetReviewQueueAsync(User, ct);

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPost("clinics")]
    public async Task<object> CreateClinic(ClinicDetails details, CancellationToken ct) =>
        new { id = await administration.SaveClinicAsync(User, null, details, ct) };

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPut("clinics/{id:int}")]
    public async Task<IActionResult> UpdateClinic(int id, ClinicDetails details, CancellationToken ct)
    {
        await administration.SaveClinicAsync(User, id, details, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPut("clinics/{id:int}/hours")]
    public async Task<IActionResult> Hours(int id, IReadOnlyList<WorkingHoursInput> hours, CancellationToken ct)
    {
        await administration.SetWorkingHoursAsync(User, id, hours, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPost("specialties")]
    public async Task<object> CreateSpecialty(SpecialtyInput input, CancellationToken ct) =>
        new { id = await administration.SaveSpecialtyAsync(User, null, input.Name, input.Description, input.IsActive, ct) };

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPut("specialties/{id:int}")]
    public async Task<IActionResult> UpdateSpecialty(int id, SpecialtyInput input, CancellationToken ct)
    {
        await administration.SaveSpecialtyAsync(User, id, input.Name, input.Description, input.IsActive, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPost("doctors/{id:int}/review")]
    public async Task<IActionResult> Review(int id, DoctorReviewInput input, CancellationToken ct)
    {
        await administration.ReviewDoctorAsync(User, id, input.Approved, input.ClinicId, input.Reason, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPost("doctors/{id:int}/clinic")]
    public async Task<IActionResult> Assign(int id, ClinicSelection input, CancellationToken ct)
    {
        await administration.AssignClinicAsync(User, id, input.ClinicId, ct);
        return NoContent();
    }

    [Authorize(Roles = "Doctor")]
    [HttpGet("doctor/review")]
    public Task<DoctorReviewItem> OwnReview(CancellationToken ct) => profiles.GetOwnReviewAsync(User, ct);

    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    [HttpPut("doctor/profile")]
    public async Task<IActionResult> Profile(DoctorDetails input, CancellationToken ct)
    {
        await profiles.UpdateDoctorAsync(User, input, ct);
        return NoContent();
    }

    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    [HttpPost("doctor/clinic")]
    public async Task<IActionResult> SelectClinic(ClinicSelection input, CancellationToken ct)
    {
        await profiles.SelectClinicAsync(User, input.ClinicId, ct);
        return NoContent();
    }

    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(5 * 1024 * 1024 + 65536)]
    [HttpPost("doctor/documents")]
    public async Task<IActionResult> Upload([FromForm] VerificationDocumentType type, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        await profiles.UploadDocumentAsync(User, type, stream, ct);
        return NoContent();
    }

    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    [HttpPost("doctor/submit")]
    public async Task<IActionResult> Submit(CancellationToken ct)
    {
        await profiles.SubmitReviewAsync(User, ct);
        return NoContent();
    }

    [Authorize(Policy = "Management")]
    [HttpGet("documents/{id:int}")]
    public async Task<IActionResult> Document(int id, CancellationToken ct)
    {
        var (content, type) = await profiles.OpenDocumentAsync(User, id, ct);
        Response.Headers.CacheControl = "no-store";
        return File(content, type, "verification" + (type == "application/pdf" ? ".pdf" : type == "image/png" ? ".png" : ".jpg"));
    }
}

public sealed record SpecialtyInput(string Name, string? Description, bool IsActive);
public sealed record DoctorReviewInput(bool Approved, int? ClinicId, string? Reason);
public sealed record ClinicSelection(int ClinicId);
