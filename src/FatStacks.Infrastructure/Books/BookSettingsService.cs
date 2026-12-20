using System.Data;
using FatStacks.Core.Contracts;
using FatStacks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FatStacks.Infrastructure.Books;

public record BookSettings(string Name, string Currency, string TimeZone, bool Locked);

public sealed class BookSettingsService
{
    public required BookDatabase Database
    {
        private get; init;
    }
    public async Task<BookSettings> LoadAsync(CancellationToken ct = default)
    {
        await using var db = Database.CreateContext();
        return await (from b in db.Books
                      join c in db.Currencies on b.CurrencyId equals c.CurrencyId
                      select new BookSettings(b.Name, c.Code, b.TimeZoneId, b.CurrencyLocked)).SingleAsync(ct);
    }
    public async Task<OperationResult<bool>> SaveAsync(string name, string currency, string timeZone)
    {
        if (name.Trim().Length is 0 or > 200 || currency is not ("USD" or "EUR" or "JPY") ||
            timeZone.Length > 100 || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
            return OperationResult<bool>.Fail("Enter a valid name, currency and time zone.", Outcome.ValidationFailure);
        await using var db = Database.CreateContext();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var book = await db.Books.FromSqlRaw("SELECT * FROM dbo.Book WITH (UPDLOCK)").SingleAsync();
        var selected = await db.Currencies.SingleAsync(c => c.Code == currency);
        if (book.CurrencyLocked && selected.CurrencyId != book.CurrencyId)
            return OperationResult<bool>.Fail("Currency is fixed after the first journal entry.", Outcome.ValidationFailure);
        book.Name = name.Trim();
        book.TimeZoneId = timeZone;
        book.CurrencyId = selected.CurrencyId;
        book.UpdateDate = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return OperationResult<bool>.Success(true);
    }
}
