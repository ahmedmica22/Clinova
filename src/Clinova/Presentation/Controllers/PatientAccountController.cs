using System.ComponentModel.DataAnnotations;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/account")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class PatientAccountController(
    IRegistrationService registration, IAccountService accounts) : ControllerBase
{
    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterPatientRequest request, CancellationToken cancellationToken)
    {
        var result = await registration.RegisterPatientAsync(request.Email, request.Password,
            request.FirstName, request.LastName, request.DateOfBirth, request.Gender, cancellationToken);
        return result.Succeeded ? StatusCode(StatusCodes.Status201Created) : BadRequest(result.Errors);
    }

    [Authorize(Policy = "PatientApi")]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new { userId = User.UserId() });

    [Authorize(Policy = "PatientApi")]
    [HttpGet("profile")]
    public Task<AccountProfile> Profile() => accounts.GetProfileAsync(User);

    [Authorize(Policy = "PatientApi")]
    [HttpPost("profile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request)
    {
        var result = await accounts.UpdateProfileAsync(User, request.FirstName, request.LastName);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }

    [Authorize(Policy = "PatientApi")]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var result = await accounts.ChangePasswordAsync(User, request.CurrentPassword, request.NewPassword);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }
}

public sealed record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required] string NewPassword);

public sealed record UpdateProfileRequest(
    [Required, MaxLength(200)] string FirstName,
    [Required, MaxLength(200)] string LastName);

public sealed record RegisterPatientRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(8)] string Password,
    [Required, MaxLength(200)] string FirstName,
    [Required, MaxLength(200)] string LastName,
    DateOnly DateOfBirth, Gender Gender);
