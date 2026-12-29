using Clinova.Application.Interfaces;
using Clinova.Infrastructure.Identity;
using Clinova.Infrastructure.Notifications;
using Clinova.Infrastructure.Payments;
using Clinova.Infrastructure.Persistence;
using Clinova.Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Extensions;

public static class InfrastructureRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContextFactory<ApplicationDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("ClinovaDb")));
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedEmail = false;
            options.SignIn.RequireConfirmedAccount = false;
            options.SignIn.RequireConfirmedPhoneNumber = false;
        })
            .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddScoped<IClinovaDbContextFactory, ClinovaDbContextFactory>();
        services.AddScoped<IProtectedFileStore, ProtectedFileStore>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<ISignInService, SignInService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<RefreshTokenStore>();
        services.AddScoped<TokenService>();
        services.AddSingleton<IPaymentGateway, MockPaymentGateway>();
        services.AddSingleton<IPushSender, MockPushSender>();
        services.AddHostedService<NotificationWorker>();
        return services;
    }
}
