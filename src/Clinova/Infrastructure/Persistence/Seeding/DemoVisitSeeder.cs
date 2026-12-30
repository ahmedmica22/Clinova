using Clinova.Application.Common;
using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Clinova.Domain;
using Clinova.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Infrastructure.Persistence.Seeding;

// Gives every demo doctor a few finished and reviewed visits and one coming booking. The visits go
// through the application's own use cases, with a clock set back to the day they took place.
internal sealed class DemoVisitSeeder
{
    private const string KeyPrefix = "demo:";
    private const int VisitsPerDoctor = 3;

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly DemoClock _clock = new();
    private readonly ScheduleService _schedules;
    private readonly SessionService _sessions;
    private readonly BookingService _bookings;
    private readonly VisitService _visits;
    private readonly MedicalRecordService _records;
    private readonly ReviewService _reviews;

    public DemoVisitSeeder(ApplicationDbContext db, UserManager<ApplicationUser> users, IServiceProvider services)
    {
        (_db, _users) = (db, users);
        T At<T>() => ActivatorUtilities.CreateInstance<T>(services, _clock);
        _schedules = services.GetRequiredService<ScheduleService>(); // reads only, no clock
        _sessions = At<SessionService>();
        _bookings = At<BookingService>();
        _visits = At<VisitService>();
        _records = At<MedicalRecordService>();
        _reviews = At<ReviewService>();
    }

    public async Task RunAsync(CancellationToken ct)
    {
        for (var index = 0; index < DemoData.Doctors.Length; index++)
        {
            var user = await _users.FindByEmailAsync(DemoData.Doctors[index].Email);
            if (user is null || await HasDemoVisitsAsync(user.Id, ct)) continue;
            var doctor = DemoDataSeeder.Actor(user.Id, Roles.Doctor);
            await SeedPastVisitsAsync(doctor, user.Id, index, ct);
            await SeedComingBookingAsync(user.Id, index, ct);
        }
    }

    private Task<bool> HasDemoVisitsAsync(string doctorUserId, CancellationToken ct) =>
        (from a in _db.Appointments
         join s in _db.WorkingSessions on a.WorkingSessionId equals s.Id
         join d in _db.Doctors on s.DoctorId equals d.Id
         where d.UserId == doctorUserId && a.IdempotencyKey!.StartsWith(KeyPrefix)
         select a.Id).AnyAsync(ct);

    // One session on the doctor's latest working day before today.
    private async Task SeedPastVisitsAsync(ClaimsPrincipal doctor, string doctorUserId, int index,
        CancellationToken ct)
    {
        _clock.Reset();
        var today = ClinicTime.DateOf(_clock.GetUtcNow());
        var own = await _schedules.OwnScheduleAsync(doctor, ct);
        var taken = await (from s in _db.WorkingSessions
                           join d in _db.Doctors on s.DoctorId equals d.Id
                           where d.UserId == doctorUserId
                           select s.Date).ToListAsync(ct);
        var date = Enumerable.Range(1, 14).Select(days => today.AddDays(-days)).First(day =>
            !taken.Contains(day) && own.Templates.Any(t => t.IsActive && t.DayOfWeek == day.DayOfWeek));
        var template = own.Templates.First(t => t.IsActive && t.DayOfWeek == date.DayOfWeek);
        var start = ClinicTime.ToUtc(date, template.StartTime);

        _clock.Set(start.AddDays(-1));
        var schedule = new ScheduleInput(template.DayOfWeek, template.StartTime, template.EndTime,
            template.BookingType, template.SlotDurationMinutes, template.MaxCapacity);
        var sessionId = await _sessions.CreateSessionAsync(doctor, new SessionInput(date, schedule, template.Id), ct);
        var booked = await BookAsync(sessionId, index, VisitsPerDoctor, ct);

        for (var visit = 0; visit < booked.Count; visit++)
        {
            var (appointmentId, patient) = booked[visit];
            _clock.Set(start.AddMinutes(30 * visit));
            await _visits.CheckInAsync(doctor, appointmentId, ct);
            await _visits.StartAsync(doctor, appointmentId, ct);
            await _records.SaveRecordAsync(doctor, appointmentId, DemoData.Record, ct);
            await _visits.CompleteAsync(doctor, appointmentId, ct);
            _clock.Set(start.AddHours(6));
            await _reviews.SubmitAsync(patient, appointmentId,
                DemoData.Reviews[(index * VisitsPerDoctor + visit) % DemoData.Reviews.Length], ct);
        }

        _clock.Set(ClinicTime.ToUtc(date, template.EndTime).AddHours(1));
        await _sessions.CloseSessionAsync(doctor, sessionId, ct);
    }

    private async Task SeedComingBookingAsync(string doctorUserId, int index, CancellationToken ct)
    {
        _clock.Reset();
        var today = ClinicTime.DateOf(_clock.GetUtcNow());
        var sessionId = await (from s in _db.WorkingSessions
                               join d in _db.Doctors on s.DoctorId equals d.Id
                               where d.UserId == doctorUserId && s.Date > today
                               orderby s.Date
                               select (int?)s.Id).FirstOrDefaultAsync(ct);
        if (sessionId is int id) await BookAsync(id, index, 1, ct);
    }

    // Patients book for themselves, each taking the next free time or queue number.
    private async Task<List<(int AppointmentId, ClaimsPrincipal Patient)>> BookAsync(int sessionId, int first,
        int count, CancellationToken ct)
    {
        var slots = await _db.AppointmentSlots.Where(s => s.WorkingSessionId == sessionId && !s.IsBlocked)
            .OrderBy(s => s.StartTime).Select(s => (int?)s.Id).ToListAsync(ct);
        var booked = new List<(int, ClaimsPrincipal)>();
        for (var step = 0; step < DemoData.Patients.Length && booked.Count < count; step++)
        {
            var demo = DemoData.Patients[(first + step) % DemoData.Patients.Length];
            var user = await _users.FindByEmailAsync(demo.Email);
            if (user is null) continue;
            var patient = DemoDataSeeder.Actor(user.Id, Roles.Patient);
            var input = new BookingInput(sessionId, slots.Count == 0 ? null : slots[booked.Count], null,
                $"{KeyPrefix}{sessionId}:{demo.Email}");
            try
            {
                booked.Add(((await _bookings.BookAsync(patient, input, ct)).Id, patient));
            }
            catch (InvalidOperationException)
            {
                // Already busy at that hour, or the time is taken: try the next patient.
            }
        }
        return booked;
    }

    // The real time, except while a past visit is being written.
    private sealed class DemoClock : TimeProvider
    {
        private DateTimeOffset? _at;

        public override DateTimeOffset GetUtcNow() => _at ?? System.GetUtcNow();

        public void Set(DateTimeOffset at) => _at = at;

        public void Reset() => _at = null;
    }
}
