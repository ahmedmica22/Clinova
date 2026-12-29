using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// Public discovery, no sign-in required.
[ApiController]
[Route("api/catalog")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class CatalogController(
    DoctorSearchService search, DoctorFileService files, ReviewService reviews) : ControllerBase
{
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

    [HttpGet("doctors/{id:int}/reviews")]
    public Task<PageResult<PublicReviewView>> Reviews(int id, CancellationToken ct, [FromQuery] int page = 1) =>
        reviews.ForDoctorAsync(id, page, ct);

    [HttpGet("doctors/{id:int}/photo")]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
    {
        var (content, type) = await files.OpenPhotoAsync(id, ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(content, type);
    }
}
