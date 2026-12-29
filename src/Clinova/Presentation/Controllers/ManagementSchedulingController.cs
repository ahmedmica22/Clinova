using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/management/scheduling")]
[Authorize(Policy = "Management")]
[TypeFilter(typeof(CatalogExceptionFilter))]
public sealed class ManagementSchedulingController(SchedulingService scheduling) : ControllerBase
{
    [HttpGet("schedule")]
    [Authorize(Roles = "Doctor")]
    public Task<object> Schedule(CancellationToken ct) => scheduling.OwnScheduleAsync(User, ct);

    [HttpPost("schedule")]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<object> AddSchedule(ScheduleInput input, CancellationToken ct) =>
        new { id = await scheduling.AddScheduleAsync(User, input, ct) };

    [HttpPost("schedule/{id:int}/deactivate")]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
    {
        await scheduling.DeactivateScheduleAsync(User, id, ct);
        return NoContent();
    }

    [HttpPost("exceptions")]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<object> Exception(ExceptionInput input, CancellationToken ct) =>
        new { id = await scheduling.AddExceptionAsync(User, input, ct) };

    [HttpPost("sessions")]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<object> Session(SessionInput input, CancellationToken ct) =>
        new { id = await scheduling.CreateSessionAsync(User, input, ct) };

    [HttpGet("bookings")]
    [Authorize(Roles = "Doctor,Receptionist")]
    public Task<IReadOnlyList<BookingView>> List(CancellationToken ct) => scheduling.ListAsync(User, ct);

    [HttpGet("sessions/{id:int}/queue")]
    [Authorize(Roles = "Doctor,Receptionist")]
    public Task<IReadOnlyList<QueueEntry>> Queue(int id, CancellationToken ct) => scheduling.QueueAsync(User, id, ct);

    [HttpPost("sessions/{id:int}/close")]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id, CancellationToken ct)
    {
        await scheduling.CloseSessionAsync(User, id, ct);
        return NoContent();
    }

    [HttpPost("bookings")]
    [Authorize(Roles = "Doctor,Receptionist")]
    [ValidateAntiForgeryToken]
    public Task<BookingView> Book(BookingInput input, CancellationToken ct) => scheduling.BookAsync(User, input, ct);

    [HttpPost("bookings/{id:int}/cancel")]
    [Authorize(Roles = "Doctor,Receptionist")]
    [ValidateAntiForgeryToken]
    public Task<BookingView> Cancel(int id, CancelInput input, CancellationToken ct) =>
        scheduling.CancelAsync(User, id, input.Reason, ct);

    [HttpPost("bookings/{id:int}/reschedule")]
    [Authorize(Roles = "Doctor,Receptionist")]
    [ValidateAntiForgeryToken]
    public Task<BookingView> Reschedule(int id, BookingInput input, CancellationToken ct) =>
        scheduling.RescheduleAsync(User, id, input, ct);

    [HttpPost("bookings/{id:int}/no-show")]
    [Authorize(Roles = "Doctor,Receptionist")]
    [ValidateAntiForgeryToken]
    public Task<BookingView> NoShow(int id, CancellationToken ct) => scheduling.MarkNoShowAsync(User, id, ct);

    [HttpPost("bookings/{id:int}/follow-up")]
    [Authorize(Roles = "Doctor,Receptionist")]
    [ValidateAntiForgeryToken]
    public Task<BookingView> FollowUp(int id, BookingInput input, CancellationToken ct) =>
        scheduling.BookFollowUpAsync(User, id, input, ct);

    [HttpPost("bookings/{id:int}/check-in")]
    [Authorize(Roles = "Doctor,Receptionist")]
    [ValidateAntiForgeryToken]
    public Task<BookingView> CheckIn(int id, CancellationToken ct) => scheduling.CheckInAsync(User, id, ct);

    [HttpPost("bookings/{id:int}/start")]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public Task<BookingView> Start(int id, CancellationToken ct) => scheduling.StartAsync(User, id, ct);

    [HttpPost("bookings/{id:int}/complete")]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public Task<BookingView> Complete(int id, CancellationToken ct) => scheduling.CompleteAsync(User, id, ct);
}
