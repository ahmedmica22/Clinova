using System.ComponentModel.DataAnnotations;
using Clinova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinova.Presentation.Controllers;

// Public self-registration; the doctor stays pending until an administrator approves.
[Route("account")]
[AllowAnonymous]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class DoctorRegistrationController(IRegistrationService registration) : Controller
{
    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("doctor-registration")]
    public async Task<IActionResult> Register(
        [FromForm] RegisterDoctorRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await registration.RegisterDoctorAsync(request.Email, request.Password,
            request.FirstName, request.LastName, request.SpecialtyId, request.Qualifications, cancellationToken);
        return LocalRedirect(result.Succeeded
            ? "/account/login?registered=true" : "/account/register-doctor?failed=true");
    }
}

public sealed record RegisterDoctorRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Password,
    [Required, MaxLength(200)] string FirstName,
    [Required, MaxLength(200)] string LastName,
    [Range(1, int.MaxValue)] int SpecialtyId,
    [Required] string Qualifications);
