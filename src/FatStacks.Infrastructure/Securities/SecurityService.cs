using System.Data;
using FatStacks.Core.Contracts;
using FatStacks.Infrastructure.Persistence;
using FatStacks.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace FatStacks.Infrastructure.Securities;

public sealed class SecurityService
{
    public required BookDatabase Database
    {
        private get; init;
    }
    public async Task<List<SecurityEntity>> ListAsync(CancellationToken ct = default)
    {
        await using var db = Database.CreateContext();
        return await db.Securities.AsNoTracking().OrderBy(s => s.Symbol).ToListAsync(ct);
    }

    public async Task<OperationResult<long>> SaveAsync(long? id, string symbol, string name, byte precision)
    {
        symbol = symbol.Trim();
        name = name.Trim();
        if (symbol.Length is 0 or > 32 || name.Length is 0 or > 200 || precision > 8)
            return OperationResult<long>.Fail("Enter a symbol, name and precision from 0 to 8.", Outcome.ValidationFailure);
        await using var db = Database.CreateContext();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var security = id.HasValue ? await db.Securities.SingleOrDefaultAsync(s => s.SecurityId == id) : new SecurityEntity { BookId = 1, CreateDate = DateTime.UtcNow };
        if (security is null || security.PrecisionLocked && security.QuantityPrecision != precision)
            return OperationResult<long>.Fail("Reload the definition. Precision is fixed after first use.", Outcome.ValidationFailure);
        if (await db.Securities.AnyAsync(s => s.Symbol == symbol && s.SecurityId != security.SecurityId))
            return OperationResult<long>.Fail("Choose a unique symbol.", Outcome.ValidationFailure);
        security.Symbol = symbol;
        security.Name = name;
        security.QuantityPrecision = precision;
        security.UpdateDate = DateTime.UtcNow;
        if (!id.HasValue)
            db.Securities.Add(security);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return OperationResult<long>.Success(security.SecurityId);
    }
}
