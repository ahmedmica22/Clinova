using System.ComponentModel.DataAnnotations;
using Clinova.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Clinova.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/account")]
[TypeFilter(typeof(CatalogExceptionFilter))]
public sealed class PatientAccountController(AccountService accounts, TokenService tokens) : ControllerBase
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
        var user = await accounts.ValidatePasswordAsync(request.Email, request.Password, ["Patient"]);
        if (user is null) return Unauthorized();
        var refreshToken = await accounts.IssueRefreshTokenAsync(user);
        if (refreshToken is null) return Conflict();
        var roles = await accounts.GetRolesAsync(user);
        return Ok(new { accessToken = tokens.CreateToken(user, roles), refreshToken });
    }

    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var result = await accounts.RotateRefreshTokenAsync(request.RefreshToken);
        if (result is null) return Unauthorized();
        var roles = await accounts.GetRolesAsync(result.Value.User);
        return Ok(new { accessToken = tokens.CreateToken(result.Value.User, roles), refreshToken = result.Value.RefreshToken });
    }

    [Authorize(Policy = "PatientApi")]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await accounts.RevokeRefreshTokenAsync(User.FindFirst("sub")?.Value ?? "");
        return NoContent();
    }

    [Authorize(Policy = "PatientApi")]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new { userId = User.FindFirst("sub")?.Value });

    [Authorize(Policy = "PatientApi")]
    [HttpPost("profile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request)
    {
        var result = await accounts.UpdateProfileAsync(User, request.FirstName, request.LastName);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }

    [Authorize(Policy = "PatientApi")]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request, [FromServices] UserManager<ApplicationUser> users)
    {
        var user = await users.FindByIdAsync(User.FindFirst("sub")?.Value ?? "");
        if (user is null || !user.IsActive) return Unauthorized();
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors.Select(e => e.Description));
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

