using FatStacks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FatStacks.Infrastructure.Securities;

public sealed record Holding(long AccountId, long SecurityId, decimal Units, decimal CarryingAmount);

public sealed class HoldingQuery
{
    public required BookDatabase Database
    {
        private get; init;
    }
    public async Task<List<Holding>> ListAsync(CancellationToken ct = default)
    {
        await using var db = Database.CreateContext();
        return await db.Database.SqlQuery<Holding>($"""
            SELECT AccountId, SecurityId, CAST(SUM(Quantity) AS decimal(28,8)) AS Units,
                   CAST(SUM(Debit - Credit) AS decimal(28,2)) AS CarryingAmount
            FROM dbo.JournalEntryLine WHERE SecurityId IS NOT NULL GROUP BY AccountId, SecurityId
            """).OrderBy(h => h.AccountId).ThenBy(h => h.SecurityId).ToListAsync(ct);
    }
}
