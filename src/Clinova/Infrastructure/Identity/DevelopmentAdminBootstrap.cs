using Clinova.Application.Common;
using Clinova.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Infrastructure.Identity;

internal static class DevelopmentAdminBootstrap
{
    public static async Task RunAsync(IServiceProvider services, IConfiguration configuration)
    {
        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Configure BootstrapAdmin:Email and Password in user secrets.");

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if ((await users.GetUsersInRoleAsync(Roles.Admin)).Count != 0)
            throw new InvalidOperationException("An administrator already exists.");
        if (await users.FindByEmailAsync(email) is not null)
            throw new InvalidOperationException("The account already exists.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = new ApplicationUser
        {
            UserName = email, Email = email, FirstName = "Clinova", LastName = "Administrator"
        };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        result = await users.AddToRoleAsync(user, Roles.Admin);
        if (!result.Succeeded)
            throw new InvalidOperationException("Could not assign the administrator role.");
        await transaction.CommitAsync();
    }
}
