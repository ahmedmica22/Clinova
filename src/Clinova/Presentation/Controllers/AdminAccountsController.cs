using Clinova.Application.Common;
using System.ComponentModel.DataAnnotations;
using Clinova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// Administrator actions on other people's accounts.
[Route("account")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class AdminAccountsController(
    IRegistrationService registration, IAccountService accounts) : Controller
{
    [HttpPost("create-receptionist")]
    public async Task<IActionResult> CreateReceptionist(
        [FromForm] CreateReceptionistRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await registration.CreateReceptionistAsync(User, request.Email, request.Password,
            request.FirstName, request.LastName, request.ClinicId, cancellationToken);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }

    [HttpPost("set-active")]
    public async Task<IActionResult> SetActive([FromForm] string userId, [FromForm] bool active) =>
        await accounts.SetAccountActiveAsync(User, userId, active) ? NoContent() : NotFound();
}

public sealed record CreateReceptionistRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Password,
    [Required, MaxLength(200)] string FirstName,
    [Required, MaxLength(200)] string LastName,
    [Range(1, int.MaxValue)] int ClinicId);
