using System.Text;
using Clinova.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Clinova.Extensions;

// Cookies for the management web app, JWT bearer for the patient API and hub.
public static class AuthenticationRegistration
{
    public static IServiceCollection AddClinovaAuthentication(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddAuthentication().AddJwtBearer(options => ConfigureJwt(options, configuration));
        services.ConfigureApplicationCookie(ConfigureCookie);
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        services.AddAuthorization(options =>
        {
            options.AddPolicy("Management", policy => policy.RequireRole("Doctor", "Receptionist", "Admin"));
            options.AddPolicy("PatientApi", policy => policy
                .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme).RequireRole("Patient"));
        });
        return services;
    }

    private static void ConfigureJwt(JwtBearerOptions options, IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"];
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            IssuerSigningKey = string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 32
                ? null : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = RejectStaleTokenAsync,
            OnMessageReceived = ReadHubTokenAsync
        };
    }

    // A token stops working when the account, its security stamp or its roles change.
    private static async Task RejectStaleTokenAsync(TokenValidatedContext context)
    {
        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByIdAsync(context.Principal?.FindFirst("sub")?.Value ?? "");
        if (user is null || !user.IsActive ||
            user.SecurityStamp != context.Principal?.FindFirst("stamp")?.Value)
        {
            context.Fail("Account is no longer valid.");
            return;
        }
        var currentRoles = await users.GetRolesAsync(user);
        if (context.Principal!.FindAll("role").Any(claim => !currentRoles.Contains(claim.Value)))
            context.Fail("Account permissions have changed.");
    }

    // WebSocket clients cannot set headers, so the hub takes the token from the query string.
    private static Task ReadHubTokenAsync(MessageReceivedContext context)
    {
        if (context.HttpContext.Request.Path.StartsWithSegments("/hubs") &&
            context.Request.Query.TryGetValue("access_token", out var token))
            context.Token = token;
        return Task.CompletedTask;
    }

    private static void ConfigureCookie(CookieAuthenticationOptions options)
    {
        options.LoginPath = "/account/login";
        var validateSecurityStamp = options.Events.OnValidatePrincipal;
        options.Events.OnValidatePrincipal = async context =>
        {
            await validateSecurityStamp(context);
            if (context.Principal is null) return;
            var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.GetUserAsync(context.Principal);
            if (user is null || !user.IsActive)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            }
        };
    }
}
