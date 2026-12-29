using Clinova.Application.Services;
using Clinova.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;

namespace Clinova.Presentation.Controllers;

[Route("account")]
[TypeFilter(typeof(CatalogExceptionFilter))]
public sealed class ManagementAccountController(
    AccountService accounts, SignInManager<ApplicationUser> signIn) : Controller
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
        [FromForm] string currentPassword, [FromForm] string newPassword,
        [FromServices] UserManager<ApplicationUser> userManager)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null || !user.IsActive) return Unauthorized();
        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors.Select(e => e.Description));
    }

    [AllowAnonymous]
    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("session")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromForm] string email, [FromForm] string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return Redirect("/account/login?failed=true");
        var user = await accounts.ValidatePasswordAsync(email, password, ["Doctor", "Receptionist", "Admin"]);
        if (user is null) return Redirect("/account/login?failed=true");
        await signIn.SignInAsync(user, isPersistent: false);
        return LocalRedirect("/");
    }

    [Authorize(Policy = "Management")]
    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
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

