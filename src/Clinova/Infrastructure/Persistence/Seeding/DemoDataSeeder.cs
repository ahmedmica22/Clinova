using Clinova.Application.Common;
using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Application.Services;
using Clinova.Domain;
using Clinova.Domain.Enums;
using Clinova.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Infrastructure.Persistence.Seeding;

// Adds what is missing from DemoData through the application's own use cases, so the usual rules
// apply. Running it again adds nothing twice and opens the sessions of the days that have come.
internal sealed class DemoDataSeeder(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    IRegistrationService registration,
    ClinicSetupService clinics,
    ScheduleService schedules,
    SessionService sessions,
    TimeProvider clock,
    string password)
{
    private const int DaysAhead = 14;

    public static async Task RunAsync(IServiceProvider services, IConfiguration configuration)
    {
        var password = configuration["DemoData:Password"];
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Configure DemoData:Password in user secrets.");

        using var scope = services.CreateScope();
        var seeder = ActivatorUtilities.CreateInstance<DemoDataSeeder>(scope.ServiceProvider, password);
        await seeder.SeedAsync(CancellationToken.None);
        await ActivatorUtilities.CreateInstance<DemoVisitSeeder>(scope.ServiceProvider)
            .RunAsync(CancellationToken.None);

        var photos = configuration["DemoData:PhotoFolder"];
        if (!string.IsNullOrWhiteSpace(photos))
            await ActivatorUtilities.CreateInstance<DemoPhotoSeeder>(scope.ServiceProvider)
                .RunAsync(photos, CancellationToken.None);
    }

    private async Task SeedAsync(CancellationToken ct)
    {
        var admin = (await users.GetUsersInRoleAsync(Roles.Admin)).FirstOrDefault(u => u.IsActive)
            ?? throw new InvalidOperationException("Create the administrator first (--bootstrap-admin).");
        var actor = Actor(admin.Id, Roles.Admin);

        await SeedClinicsAsync(actor, ct);
        await SeedSpecialtiesAsync(actor, ct);
        var index = 0;
        foreach (var doctor in DemoData.Doctors)
            await SeedDoctorAsync(doctor, index++, admin.Id, ct);
        foreach (var patient in DemoData.Patients)
            await SeedPatientAsync(patient, ct);
    }

    private async Task SeedClinicsAsync(ClaimsPrincipal admin, CancellationToken ct)
    {
        WorkingHoursInput[] hours = Enum.GetValues<DayOfWeek>().Where(day => day != DayOfWeek.Friday)
            .Select(day => new WorkingHoursInput(day, new(9, 0), new(22, 0))).ToArray();
        foreach (var clinic in DemoData.Clinics)
        {
            if (await db.Clinics.AnyAsync(c => c.Name == clinic.Name, ct)) continue;
            var id = await clinics.SaveClinicAsync(admin, null, clinic, ct);
            await clinics.SetWorkingHoursAsync(admin, id, hours, ct);
        }
    }

    private async Task SeedSpecialtiesAsync(ClaimsPrincipal admin, CancellationToken ct)
    {
        foreach (var name in DemoData.Doctors.Select(d => d.Specialty).Distinct())
        {
            if (!await db.Specialties.AnyAsync(s => s.Name == name, ct))
                await clinics.SaveSpecialtyAsync(admin, null, name, null, true, ct);
        }
    }

    private async Task SeedDoctorAsync(DemoData.DemoDoctor demo, int index, string adminId, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(demo.Email);
        if (user is null)
        {
            var specialtyId = await db.Specialties.Where(s => s.Name == demo.Specialty).Select(s => s.Id)
                .SingleAsync(ct);
            Require(await registration.RegisterDoctorAsync(demo.Email, password, demo.FirstName, demo.LastName,
                specialtyId, demo.Qualifications, ct), demo.Email);
            user = await users.FindByEmailAsync(demo.Email);
        }

        var doctor = await db.Doctors.SingleAsync(d => d.UserId == user!.Id, ct);
        if (doctor.VerificationStatus == DoctorVerificationStatus.Pending)
        {
            var clinicId = await db.Clinics.Where(c => c.Name == demo.Clinic).Select(c => c.Id).FirstAsync(ct);
            doctor.UpdateProfessionalDetails(doctor.SpecialtyId, demo.Biography, demo.Qualifications,
                demo.Years, demo.Fee, demo.FollowUpFee, 14);
            doctor.Review(true, clinicId, null, adminId, clock.GetUtcNow());
            await db.SaveChangesAsync(ct);
        }

        await SeedScheduleAsync(Actor(user!.Id, Roles.Doctor), index, ct);
    }

    // Three days a week, mornings or evenings, so doctors differ. Every third one works by queue.
    private async Task SeedScheduleAsync(ClaimsPrincipal doctor, int index, CancellationToken ct)
    {
        var own = await schedules.OwnScheduleAsync(doctor, ct);
        if (own.Templates.Count == 0)
        {
            DayOfWeek[] days = index % 2 == 0
                ? [DayOfWeek.Saturday, DayOfWeek.Monday, DayOfWeek.Wednesday]
                : [DayOfWeek.Sunday, DayOfWeek.Tuesday, DayOfWeek.Thursday];
            var (start, end) = index % 4 < 2
                ? (new TimeOnly(10, 0), new TimeOnly(14, 0))
                : (new TimeOnly(17, 0), new TimeOnly(21, 0));
            var queue = index % 3 == 2;
            foreach (var day in days)
                await schedules.AddScheduleAsync(doctor, new ScheduleInput(day, start, end,
                    queue ? BookingType.Queue : BookingType.FixedTimeSlot,
                    queue ? null : 30, queue ? 20 : null), ct);
            own = await schedules.OwnScheduleAsync(doctor, ct);
        }

        await OpenSessionsAsync(doctor, own, ct);
    }

    private async Task OpenSessionsAsync(ClaimsPrincipal doctor, OwnScheduleView own, CancellationToken ct)
    {
        var userId = doctor.FindFirstValue(ClaimTypes.NameIdentifier);
        var taken = await (from session in db.WorkingSessions
                           join d in db.Doctors on session.DoctorId equals d.Id
                           where d.UserId == userId
                           select session.Date).ToListAsync(ct);
        var today = ClinicTime.DateOf(clock.GetUtcNow());
        for (var date = today; date <= today.AddDays(DaysAhead); date = date.AddDays(1))
        {
            var template = own.Templates.FirstOrDefault(t => t.IsActive && t.DayOfWeek == date.DayOfWeek);
            if (template is null || taken.Contains(date) ||
                ClinicTime.ToUtc(date, template.StartTime) <= clock.GetUtcNow() ||
                own.Exceptions.Any(e => e.Date == date)) continue;
            var input = new ScheduleInput(template.DayOfWeek, template.StartTime, template.EndTime,
                template.BookingType, template.SlotDurationMinutes, template.MaxCapacity);
            await sessions.CreateSessionAsync(doctor, new SessionInput(date, input, template.Id), ct);
        }
    }

    private async Task SeedPatientAsync(DemoData.DemoPatient demo, CancellationToken ct)
    {
        if (await users.FindByEmailAsync(demo.Email) is not null) return;
        Require(await registration.RegisterPatientAsync(demo.Email, password, demo.FirstName, demo.LastName,
            demo.Born, demo.Gender, ct), demo.Email);
    }

    private static void Require(AccountResult result, string email)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"{email}: {string.Join("; ", result.Errors)}");
    }

    internal static ClaimsPrincipal Actor(string userId, string role) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Role, role)], "DemoData"));
}
