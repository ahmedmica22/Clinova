using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

// What happens on the visit day: queue, arrival and consultation.
[ApiController]
[Route("api/management/scheduling")]
[Authorize(Roles = Roles.Staff)]
[AutoValidateAntiforgeryToken]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class VisitsController(VisitService visits) : ControllerBase
{
    [HttpGet("sessions/{id:int}/queue")]
    public Task<IReadOnlyList<QueueEntry>> Queue(int id, CancellationToken ct) => visits.QueueAsync(User, id, ct);

    [HttpPost("bookings/{id:int}/check-in")]
    public Task<BookingView> CheckIn(int id, CancellationToken ct) => visits.CheckInAsync(User, id, ct);

    [HttpPost("bookings/{id:int}/no-show")]
    public Task<BookingView> NoShow(int id, CancellationToken ct) => visits.MarkNoShowAsync(User, id, ct);

    [HttpPost("bookings/{id:int}/start")]
    [Authorize(Roles = Roles.Doctor)]
    public Task<BookingView> Start(int id, CancellationToken ct) => visits.StartAsync(User, id, ct);

    [HttpPost("bookings/{id:int}/complete")]
    [Authorize(Roles = Roles.Doctor)]
    public Task<BookingView> Complete(int id, CancellationToken ct) => visits.CompleteAsync(User, id, ct);
}
