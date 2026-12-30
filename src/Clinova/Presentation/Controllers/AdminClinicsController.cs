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
public sealed class AdminClinicsController(ClinicSetupService clinics) : ControllerBase
{
    [HttpGet("admin")]
    public Task<AdminCatalogView> Catalog(CancellationToken ct) => clinics.GetAdminCatalogAsync(User, ct);

    [HttpPost("clinics")]
    public async Task<object> CreateClinic(ClinicDetails details, CancellationToken ct) =>
        new { id = await clinics.SaveClinicAsync(User, null, details, ct) };

    [HttpPut("clinics/{id:int}")]
    public async Task<IActionResult> UpdateClinic(int id, ClinicDetails details, CancellationToken ct)
    {
        await clinics.SaveClinicAsync(User, id, details, ct);
        return NoContent();
    }

    [HttpPut("clinics/{id:int}/hours")]
    public async Task<IActionResult> SetHours(int id, IReadOnlyList<WorkingHoursInput> hours, CancellationToken ct)
    {
        await clinics.SetWorkingHoursAsync(User, id, hours, ct);
        return NoContent();
    }

    [HttpPost("specialties")]
    public async Task<object> CreateSpecialty(SpecialtyInput input, CancellationToken ct) =>
        new { id = await clinics.SaveSpecialtyAsync(User, null, input.Name, input.Description, input.IsActive, ct) };

    [HttpPut("specialties/{id:int}")]
    public async Task<IActionResult> UpdateSpecialty(int id, SpecialtyInput input, CancellationToken ct)
    {
        await clinics.SaveSpecialtyAsync(User, id, input.Name, input.Description, input.IsActive, ct);
        return NoContent();
    }
}

public sealed record SpecialtyInput(string Name, string? Description, bool IsActive);
