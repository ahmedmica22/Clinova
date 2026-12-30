using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/appointments")]
[Authorize(Policy = "PatientApi")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class PatientAppointmentsController(PatientAppointmentService appointments) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<PatientAppointmentView>> List(CancellationToken ct) => appointments.ListAsync(User, ct);
}
