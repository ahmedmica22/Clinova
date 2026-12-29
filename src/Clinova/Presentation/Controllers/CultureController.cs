using Clinova.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// Remembers the chosen screen language and returns to the page.
[Route("culture")]
[AllowAnonymous]
public sealed class CultureController : Controller
{
    [HttpGet]
    public IActionResult Set([FromQuery] string culture, [FromQuery] string? returnUrl)
    {
        var chosen = culture == LocalizationRegistration.Arabic
            ? LocalizationRegistration.Arabic : LocalizationRegistration.English;
        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(chosen)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true });
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}
