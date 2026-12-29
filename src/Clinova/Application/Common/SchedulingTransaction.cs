using System.Data;
using Clinova.Application.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinova.Application.Common;

internal static class SchedulingTransaction
{
    // Every scheduling write is serializable and holds the shared scheduling lock.
    public static async Task<IDbContextTransaction> BeginSchedulingAsync(this IClinovaDbContext db,
        CancellationToken ct)
    {
        var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await db.AcquireSchedulingLockAsync(ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
