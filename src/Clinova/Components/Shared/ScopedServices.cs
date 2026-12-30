using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;

namespace Clinova.Components.Shared;

// Identity services hold a database context, so a screen uses them in a short scope of their own.
public static class ScopedServices
{
    public static async Task<TResult> UseAsync<TService, TResult>(this IServiceScopeFactory scopes,
        Func<TService, Task<TResult>> use) where TService : notnull
    {
        await using var scope = scopes.CreateAsyncScope();
        return await use(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public static Task<AccountProfile> ProfileAsync(this IServiceScopeFactory scopes, ClaimsPrincipal user) =>
        scopes.UseAsync<IAccountService, AccountProfile>(s => s.GetProfileAsync(user));
}
