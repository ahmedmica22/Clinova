using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// Protected photos for the web pages: the staff member's own, and other people's for the administrator.
[ApiController]
[Route("account/photo")]
[Authorize]
[TypeFilter(typeof(ApiExceptionFilter))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountPhotoController(ProfilePhotoService photos) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        this.Photo(await photos.OpenOwnAsync(User, ct));

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> Account(string userId, CancellationToken ct) =>
        this.Photo(await photos.OpenUserAsync(User, userId, ct));

    [HttpGet("doctor/{doctorId:int}")]
    public async Task<IActionResult> Doctor(int doctorId, CancellationToken ct) =>
        this.Photo(await photos.OpenDoctorAsync(User, doctorId, ct));
}
