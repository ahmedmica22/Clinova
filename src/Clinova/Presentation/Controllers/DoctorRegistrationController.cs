using System.ComponentModel.DataAnnotations;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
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
public sealed class DoctorRegistrationController(IRegistrationService registration, ISignInService signIn) : Controller
{
    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("doctor-registration")]
    [RequestSizeLimit(2 * UploadLimits.Document + UploadLimits.Megabyte)]
    public async Task<IActionResult> Register(
        [FromForm] RegisterDoctorRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!IsAcceptedSize(request.MedicalSyndicateCard) || !IsAcceptedSize(request.QualificationCertificate))
            return LocalRedirect("/account/register-doctor?failed=true");
        using var license = request.MedicalSyndicateCard!.OpenReadStream();
        using var certificate = request.QualificationCertificate!.OpenReadStream();
        AccountResult result;
        try
        {
            result = await registration.RegisterDoctorWithDocumentsAsync(request.Email, request.Password,
                request.FirstName, request.LastName, request.SpecialtyId, license, certificate, cancellationToken);
        }
        catch (ArgumentException)
        {
            return LocalRedirect("/account/register-doctor?failed=true");
        }
        if (!result.Succeeded) return LocalRedirect("/account/register-doctor?failed=true");
        return LocalRedirect(await signIn.SignInManagementAsync(request.Email, request.Password)
            ? "/doctor/verification-status" : "/account/login?registered=true");
    }

    private static bool IsAcceptedSize(IFormFile? file) => file is { Length: > 0 and <= UploadLimits.Document };
}

public sealed record RegisterDoctorRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Password,
    [Required, MaxLength(200)] string FirstName,
    [Required, MaxLength(200)] string LastName,
    [Range(1, int.MaxValue)] int SpecialtyId,
    [Required] IFormFile MedicalSyndicateCard,
    [Required] IFormFile QualificationCertificate);
