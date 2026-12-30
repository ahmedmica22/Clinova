using Clinova.Components;
using Clinova.Components.Shared;
using Clinova.Extensions;
using Clinova.Infrastructure.Identity;
using Clinova.Presentation.Hubs;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddMudServices();
builder.Services.AddClinovaLocalization();
builder.Services.AddScoped<UiActions>();
builder.Services.AddControllersWithViews();
builder.Services.AddProblemDetails();
builder.Services.AddLiveUpdates();
builder.Services.AddClinovaRateLimiting();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAssistant(builder.Configuration);
// Must follow AddInfrastructure, which registers Identity and its default schemes.
builder.Services.AddClinovaAuthentication(builder.Configuration);

var app = builder.Build();

if (args.Contains("--bootstrap-admin"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Administrator bootstrap is available only in Development.");
    await DevelopmentAdminBootstrap.RunAsync(app.Services, app.Configuration);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseSecurityHeaders();
app.UseNotFoundPages();
app.UseClinovaLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapControllers();
app.MapHub<PatientHub>("/hubs/patient", options => options.CloseOnAuthenticationExpiration = true)
    .RequireAuthorization("PatientApi")
    .DisableAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
