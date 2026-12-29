using System.ComponentModel.DataAnnotations;
using Clinova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinova.Presentation.Controllers;

[Route("account")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class ManagementAccountController(IAccountService accounts) : Controller
{
    [Authorize(Policy = "Management")]
    [HttpPost("profile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile([FromForm] string firstName, [FromForm] string lastName)
    {
        var result = await accounts.UpdateProfileAsync(User, firstName, lastName);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }

    [AllowAnonymous]
    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("doctor-registration")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterDoctor(
        [FromForm] RegisterDoctorRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await accounts.RegisterDoctorAsync(request.Email, request.Password,
            request.FirstName, request.LastName, request.SpecialtyId, request.Qualifications, cancellationToken);
        if (!result.Succeeded) return BadRequest(result.Errors);
        return LocalRedirect("/account/login");
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("create-receptionist")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReceptionist(
        [FromForm] CreateReceptionistRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await accounts.CreateReceptionistAsync(User, request.Email, request.Password,
            request.FirstName, request.LastName, request.ClinicId, cancellationToken);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("set-active")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive([FromForm] string userId, [FromForm] bool active) =>
        await accounts.SetAccountActiveAsync(User, userId, active) ? NoContent() : NotFound();

    [Authorize(Policy = "Management")]
    [HttpPost("change-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        [FromForm] string currentPassword, [FromForm] string newPassword)
    {
        var result = await accounts.ChangePasswordAsync(User, currentPassword, newPassword);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }

    [AllowAnonymous]
    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("session")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromForm] string email, [FromForm] string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return Redirect("/account/login?failed=true");
        if (!await accounts.SignInManagementAsync(email, password)) return Redirect("/account/login?failed=true");
        return LocalRedirect("/");
    }

    [Authorize(Policy = "Management")]
    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await accounts.SignOutManagementAsync();
        return LocalRedirect("/account/login");
    }
}

public sealed record RegisterDoctorRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Password,
    [Required, MaxLength(200)] string FirstName,
    [Required, MaxLength(200)] string LastName,
    [Range(1, int.MaxValue)] int SpecialtyId,
    [Required] string Qualifications);

public sealed record CreateReceptionistRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Password,
    [Required, MaxLength(200)] string FirstName,
    [Required, MaxLength(200)] string LastName,
    [Range(1, int.MaxValue)] int ClinicId);

