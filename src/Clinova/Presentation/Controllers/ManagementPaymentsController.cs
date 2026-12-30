using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/management/payments")]
[Authorize(Roles = Roles.Staff)]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class ManagementPaymentsController(PaymentService payments) : ControllerBase
{
    [HttpGet("appointments/{appointmentId:int}")]
    public Task<AppointmentPaymentView> Appointment(int appointmentId, CancellationToken ct) =>
        payments.ForAppointmentAsync(User, appointmentId, ct);

    [HttpPost("appointments/{appointmentId:int}")]
    public Task<PaymentView> Record(int appointmentId, ClinicPaymentInput input, CancellationToken ct) =>
        payments.RecordAtClinicAsync(User, appointmentId, input, ct);
}
