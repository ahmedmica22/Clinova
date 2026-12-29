using Clinova.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Infrastructure.Persistence;

public sealed class ClinovaDbContextFactory(IDbContextFactory<ApplicationDbContext> factory)
    : IClinovaDbContextFactory
{
    public async Task<IClinovaDbContext> CreateAsync(CancellationToken cancellationToken) =>
        await factory.CreateDbContextAsync(cancellationToken);
}
