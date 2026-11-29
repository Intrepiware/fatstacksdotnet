using FatStacks.Core.Accounts;
using FatStacks.Core.Calendar;
using FatStacks.Core.Connections;
using FatStacks.Core.Contracts;
using FatStacks.Core.Journal;
using FatStacks.Core.Securities;
using FatStacks.Infrastructure.Books;
using FatStacks.Infrastructure.Persistence.Entities;
using FatStacks.Infrastructure.Securities;

namespace FatStacks.Desktop.ViewModels;

public sealed class BookSettingsViewModel(BookSettingsService service, BookSession session)
{
    public Task<BookSettings> LoadAsync() => service.LoadAsync();
    public async Task<OperationResult<bool>> SaveAsync(string name, string currency, string zone)
    {
        using var write = session.BeginWrite();
        var result = await service.SaveAsync(name, currency, zone);
        if (result.IsSuccess)
            session.ApplySettings(name.Trim(), currency, zone);
        return result;
    }
}

public sealed class SecuritySetupViewModel(SecurityService service, BookSession session)
{
    public Task<List<SecurityEntity>> ListAsync() => service.ListAsync();
    public async Task<OperationResult<long>> SaveAsync(long? id, string symbol, string name, byte precision)
    {
        using var write = session.BeginWrite();
        return await service.SaveAsync(id, symbol, name, precision);
    }
}

public sealed class HoldingEntryViewModel(HoldingService service, SecurityService securities, HoldingQuery holdings,
    IAccountService accounts, BookSession session, BookCalendar calendar)
{
    public string Currency => session.Book.CurrencyCode;
    public DateOnly Today => calendar.Today;
    public IReadOnlyList<AccountRecord> Accounts { get; private set; } = [];
    public List<SecurityEntity> Securities { get; private set; } = [];
    public List<string> Positions { get; } = [];
    public JournalSaveResult? Saved
    {
        get; private set;
    }
    public async Task LoadAsync()
    {
        Accounts = await accounts.ListAsync();
        Securities = await securities.ListAsync();
        foreach (var h in await holdings.ListAsync())
        {
            var security = Securities.Single(s => s.SecurityId == h.SecurityId);
            var path = AccountCatalog.Path(Accounts.Single(a => a.AccountId == h.AccountId), Accounts);
            Positions.Add($"{path} · {security.Symbol} · {h.Units.ToString("F" + security.QuantityPrecision)} units · {Currency} {h.CarryingAmount.ToString(Currency == "JPY" ? "N0" : "N2")}");
        }
    }
    public async Task<string> SaveAsync(HoldingAction action, SecurityEntity security, long debit, long credit,
        string units, string amount, DateTime date, string description, JournalRequest? original)
    {
        if (!JournalAmountInput.TryParse(units, out var quantity, security.QuantityPrecision) || !JournalAmountInput.TryParse(amount, out var money))
            return "Enter exact units and carrying amount at the supported precision.";
        var result = await service.SaveAsync(new(action, security.SecurityId, security.QuantityPrecision, debit, credit,
            quantity, money, DateOnly.FromDateTime(date), description), original);
        Saved = result.Value;
        return result.Message;
    }
}
