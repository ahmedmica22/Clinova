using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// Online payment here is simulated: no real money moves.
[ApiController]
[Route("api/patient/payments")]
[Authorize(Policy = "PatientApi")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class PatientPaymentsController(PaymentService payments) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<PaymentView>> History(CancellationToken ct) => payments.OwnHistoryAsync(User, ct);

    [HttpGet("appointments/{appointmentId:int}")]
    public Task<AppointmentPaymentView> Appointment(int appointmentId, CancellationToken ct) =>
        payments.ForAppointmentAsync(User, appointmentId, ct);

    [HttpPost("appointments/{appointmentId:int}")]
    public Task<PaymentView> PayOnline(int appointmentId, OnlinePaymentInput input, CancellationToken ct) =>
        payments.PayOnlineAsync(User, appointmentId, input, ct);
}
