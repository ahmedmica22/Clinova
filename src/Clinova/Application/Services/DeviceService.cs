using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Patients register the devices that should receive their pushes.
public sealed class DeviceService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    private const int TokenLimit = 4096;

    public async Task RegisterAsync(ClaimsPrincipal actor, DeviceInput input, CancellationToken ct)
    {
        var hash = HashOf(input.Token);
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, Roles.Patient, ct);
        var device = await db.DeviceTokens.SingleOrDefaultAsync(d => d.TokenHash == hash, ct);
        if (device is null) db.DeviceTokens.Add(new DeviceToken(userId, input.Token, input.Platform, clock.GetUtcNow()));
        else device.AssignTo(userId, input.Platform, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveAsync(ClaimsPrincipal actor, string token, CancellationToken ct)
    {
        var hash = HashOf(token);
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, Roles.Patient, ct);
        var device = await db.DeviceTokens.SingleOrDefaultAsync(d => d.TokenHash == hash && d.UserId == userId, ct);
        device?.Deactivate(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    private static string HashOf(string? token) =>
        string.IsNullOrWhiteSpace(token) || token.Length > TokenLimit
            ? throw new ArgumentException("A device token is required.")
            : DeviceToken.Hash(token);
}
