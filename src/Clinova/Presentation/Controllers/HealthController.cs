using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    // Liveness only; does not assert database or external provider readiness.
    [HttpGet]
    public ActionResult<HealthResponse> Get() => Ok(new HealthResponse("Clinova", "Healthy"));
}

public sealed record HealthResponse(string Application, string Status);
