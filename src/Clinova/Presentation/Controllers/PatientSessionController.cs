using System.ComponentModel.DataAnnotations;
using Clinova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/account")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class PatientSessionController(ISignInService signIn) : ControllerBase
{
    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var session = await signIn.SignInPatientAsync(request.Email, request.Password);
        return session is null ? Unauthorized() : Ok(session);
    }

    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var session = await signIn.RefreshPatientAsync(request.RefreshToken);
        return session is null ? Unauthorized() : Ok(session);
    }

    [Authorize(Policy = "PatientApi")]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutPatientAsync(User);
        return NoContent();
    }
}

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Password);

public sealed record RefreshRequest([Required, MaxLength(600)] string RefreshToken);
