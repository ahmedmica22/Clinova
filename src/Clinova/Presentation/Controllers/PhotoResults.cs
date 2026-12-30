using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// A person who has not chosen a photo is answered with "not found".
internal static class PhotoResults
{
    public static IActionResult Photo(this ControllerBase controller, (Stream Content, string ContentType)? photo) =>
        photo is { } found ? controller.File(found.Content, found.ContentType) : controller.NotFound();
}
