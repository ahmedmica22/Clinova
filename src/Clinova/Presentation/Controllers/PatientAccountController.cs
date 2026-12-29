using System.ComponentModel.DataAnnotations;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/account")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class PatientAccountController(IAccountService accounts) : ControllerBase
{
    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterPatientRequest request, CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterPatientAsync(request.Email, request.Password,
            request.FirstName, request.LastName, request.DateOfBirth, request.Gender, cancellationToken);
        return result.Succeeded ? StatusCode(StatusCodes.Status201Created) : BadRequest(result.Errors);
    }

    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var session = await accounts.SignInPatientAsync(request.Email, request.Password);
        return session is null ? Unauthorized() : Ok(session);
    }

    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var session = await accounts.RefreshPatientAsync(request.RefreshToken);
        return session is null ? Unauthorized() : Ok(session);
    }

    [Authorize(Policy = "PatientApi")]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await accounts.SignOutPatientAsync(User);
        return NoContent();
    }

    [Authorize(Policy = "PatientApi")]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new { userId = User.UserId() });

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

public sealed record RefreshRequest([Required, MaxLength(600)] string RefreshToken);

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

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Password);

