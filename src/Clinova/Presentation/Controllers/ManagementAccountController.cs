using Clinova.Application.Interfaces;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinova.Presentation.Controllers;

// A management user's own session and account.
[Route("account")]
[Authorize(Policy = "Management")]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class ManagementAccountController(
    ISignInService signIn, IAccountService accounts) : Controller
{
    [AllowAnonymous]
    [EnableRateLimiting("AccountAttempts")]
    [HttpPost("session")]
    public async Task<IActionResult> Login([FromForm] string email, [FromForm] string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return Redirect("/account/login?failed=true");
        if (!await signIn.SignInManagementAsync(email, password)) return Redirect("/account/login?failed=true");
        return LocalRedirect(await signIn.IsDoctorAwaitingApprovalAsync(email) ? "/doctor/verification-status" : "/");
    }

    [HttpGet("~/api/catalog/antiforgery")]
    public object Antiforgery([FromServices] IAntiforgery antiforgery) =>
        new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken };

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutManagementAsync();
        return LocalRedirect("/account/login");
    }

    [HttpPost("profile")]
    public async Task<IActionResult> UpdateProfile([FromForm] string firstName, [FromForm] string lastName)
    {
        var result = await accounts.UpdateProfileAsync(User, firstName, lastName);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        [FromForm] string currentPassword, [FromForm] string newPassword)
    {
        var result = await accounts.ChangePasswordAsync(User, currentPassword, newPassword);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }
}
