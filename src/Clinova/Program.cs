using System.Text;
using System.Threading.RateLimiting;
using Clinova.Application.Interfaces;
using Clinova.Application.Services;
using Clinova.Components;
using Clinova.Infrastructure.Identity;
using Clinova.Infrastructure.Persistence;
using Clinova.Infrastructure.Storage;
using Clinova.Presentation.Hubs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddMudServices();
builder.Services.AddControllersWithViews();
builder.Services.AddProblemDetails();
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ClinovaDb")));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = false;
    options.SignIn.RequireConfirmedAccount = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;
})
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddAuthentication().AddJwtBearer(options =>
{
    var key = builder.Configuration["Jwt:Key"];
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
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
        OnTokenValidated = async context =>
        {
            var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(context.Principal?.FindFirst("sub")?.Value ?? "");
            if (user is null || !user.IsActive ||
                user.SecurityStamp != context.Principal?.FindFirst("stamp")?.Value)
                context.Fail("Account is no longer valid.");
            else
            {
                var currentRoles = await users.GetRolesAsync(user);
                if (context.Principal!.FindAll("role").Any(claim => !currentRoles.Contains(claim.Value)))
                    context.Fail("Account permissions have changed.");
            }
        },
        OnMessageReceived = context =>
        {
            if (context.HttpContext.Request.Path.StartsWithSegments("/hubs") &&
                context.Request.Query.TryGetValue("access_token", out var token))
                context.Token = token;
            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Management", policy => policy.RequireRole("Doctor", "Receptionist", "Admin"));
    options.AddPolicy("PatientApi", policy => policy
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme).RequireRole("Patient"));
});
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    var validate = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async context =>
    {
        await validate(context);
        if (context.Principal is null) return;
        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.GetUserAsync(context.Principal);
        if (user is null || !user.IsActive)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IClinovaDbContextFactory, ClinovaDbContextFactory>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<IProtectedFileStore, ProtectedFileStore>();
builder.Services.AddScoped<DoctorSearchService>();
builder.Services.AddScoped<DoctorProfileService>();
builder.Services.AddScoped<ClinicAdministrationService>();
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<VisitService>();
builder.Services.AddScoped<MedicalRecordService>();
builder.Services.AddSignalR();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("AccountAttempts", context => RateLimitPartition.GetFixedWindowLimiter(
        (context.Connection.RemoteIpAddress?.ToString() ?? "unknown") + ":" +
        (context.GetEndpoint()?.DisplayName ?? "account"),
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

var app = builder.Build();

if (args.Contains("--bootstrap-admin"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Administrator bootstrap is available only in Development.");
    await DevelopmentAdminBootstrap.RunAsync(app.Services, app.Configuration);
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapControllers();
app.MapHub<PatientHub>("/hubs/patient", options =>
    options.CloseOnAuthenticationExpiration = true)
    .RequireAuthorization("PatientApi")
    .DisableAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
