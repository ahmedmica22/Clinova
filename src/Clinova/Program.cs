using Clinova.Components;
using Clinova.Components.Shared;
using Clinova.Extensions;
using Clinova.Infrastructure.Identity;
using Clinova.Infrastructure.Persistence.Seeding;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddMudServices();
builder.Services.AddClinovaLocalization();
builder.Services.AddScoped<UiActions>();
builder.Services.AddControllersWithViews();
builder.Services.AddProblemDetails();
if (builder.Environment.IsDevelopment() && builder.Configuration["ExpoWeb:Origin"] is string expoOrigin)
{
    builder.Services.AddCors(options => options.AddPolicy("ExpoWeb", policy =>
        policy.WithOrigins(expoOrigin).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
}
builder.Services.AddLiveUpdates();
builder.Services.AddClinovaRateLimiting();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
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

if (args.Contains("--seed-demo"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Demo data is available only in Development.");
    await DemoDataSeeder.RunAsync(app.Services, app.Configuration);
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
if (app.Environment.IsDevelopment() && app.Configuration["ExpoWeb:Origin"] is string)
{
    app.UseCors("ExpoWeb");
}
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapControllers();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
