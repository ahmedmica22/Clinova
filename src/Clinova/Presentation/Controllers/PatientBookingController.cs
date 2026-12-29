using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/bookings")]
[Authorize(Policy = "PatientApi")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class PatientBookingController(BookingService bookings) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<BookingView>> List(CancellationToken ct) => bookings.ListAsync(User, ct);

    [HttpPost]
    public Task<BookingView> Book(BookingInput input, CancellationToken ct) => bookings.BookAsync(User, input, ct);

    [HttpPost("{id:int}/cancel")]
    public Task<BookingView> Cancel(int id, CancelInput input, CancellationToken ct) =>
        bookings.CancelAsync(User, id, input.Reason, ct);

    [HttpPost("{id:int}/reschedule")]
    public Task<BookingView> Reschedule(int id, BookingInput input, CancellationToken ct) =>
        bookings.RescheduleAsync(User, id, input, ct);

    [HttpPost("{id:int}/follow-up")]
    public Task<BookingView> FollowUp(int id, BookingInput input, CancellationToken ct) =>
        bookings.BookFollowUpAsync(User, id, input, ct);
}

public sealed record CancelInput(string? Reason);

[ApiController]
[Route("api/availability")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class AvailabilityController(ScheduleService schedules) : ControllerBase
{
    [HttpGet("{doctorId:int}")]
    public Task<IReadOnlyList<SessionView>> Get(int doctorId, [FromQuery] DateOnly date, CancellationToken ct) =>
        schedules.AvailabilityAsync(doctorId, date, ct);
}
