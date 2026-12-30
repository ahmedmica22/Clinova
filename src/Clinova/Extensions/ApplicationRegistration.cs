using Clinova.Application.Services;

namespace Clinova.Extensions;

public static class ApplicationRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<DoctorSearchService>();
        services.AddScoped<DoctorProfileService>();
        services.AddScoped<DoctorFileService>();
        services.AddScoped<ProfilePhotoService>();
        services.AddScoped<DoctorApprovalService>();
        services.AddScoped<ClinicSetupService>();
        services.AddScoped<StaffService>();
        services.AddScoped<ScheduleService>();
        services.AddScoped<SessionService>();
        services.AddScoped<BookingService>();
        services.AddScoped<PatientAppointmentService>();
        services.AddScoped<VisitService>();
        services.AddScoped<MedicalRecordService>();
        services.AddScoped<PrescriptionService>();
        services.AddScoped<RecordReadingService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<RevenueReportService>();
        services.AddScoped<ReviewService>();
        services.AddScoped<ReviewModerationService>();
        services.AddScoped<LiveAnnouncer>();
        services.AddScoped<NotificationService>();
        services.AddScoped<NotificationDelivery>();
        services.AddScoped<DeviceService>();
        services.AddScoped<AppointmentBoardService>();
        services.AddScoped<StatisticsService>();
        return services;
    }
}
