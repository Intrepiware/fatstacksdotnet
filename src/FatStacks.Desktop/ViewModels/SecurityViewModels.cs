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

public sealed class BookSettingsViewModel
{
    public required BookSettingsService Service
    {
        private get; init;
    }
    public required BookSession Session
    {
        private get; init;
    }
    public CancellationToken SessionReads => Session.Reads.Token;
    public Task<BookSettings> LoadAsync(CancellationToken ct) => Service.LoadAsync(ct);
    public async Task<OperationResult<bool>> SaveAsync(string name, string currency, string zone)
    {
        using var write = Session.BeginWrite();
        var result = await Service.SaveAsync(name, currency, zone);
        if (result.IsSuccess)
            Session.ApplySettings(name.Trim(), currency, zone);
        return result;
    }
}

public sealed class SecuritySetupViewModel
{
    public required SecurityService Service
    {
        private get; init;
    }
    public required BookSession Session
    {
        private get; init;
    }
    public CancellationToken SessionReads => Session.Reads.Token;
    public Task<List<SecurityEntity>> ListAsync(CancellationToken ct) => Service.ListAsync(ct);
    public async Task<OperationResult<long>> SaveAsync(long? id, string symbol, string name, byte precision)
    {
        using var write = Session.BeginWrite();
        return await Service.SaveAsync(id, symbol, name, precision);
    }
}

public sealed class HoldingEntryViewModel
{
    public required HoldingService Service
    {
        private get; init;
    }
    public required SecurityService Definitions
    {
        private get; init;
    }
    public required HoldingQuery HoldingQuery
    {
        private get; init;
    }
    public required IAccountService AccountService
    {
        private get; init;
    }
    public required BookSession Session
    {
        private get; init;
    }
    public required BookCalendar Calendar
    {
        private get; init;
    }
    public CancellationToken SessionReads => Session.Reads.Token;
    public string Currency => Session.Book.CurrencyCode;
    public DateOnly Today => Calendar.Today;
    public IReadOnlyList<AccountRecord> Accounts { get; private set; } = [];
    public List<SecurityEntity> Securities { get; private set; } = [];
    public List<string> Positions { get; } = [];
    public JournalSaveResult? Saved
    {
        get; private set;
    }
    public async Task LoadAsync(CancellationToken ct)
    {
        var accounts = await AccountService.ListAsync(ct);
        var definitions = await Definitions.ListAsync(ct);
        var holdings = await HoldingQuery.ListAsync(ct);
        ct.ThrowIfCancellationRequested();
        Accounts = accounts;
        Securities = definitions;
        Positions.Clear();
        foreach (var holding in holdings)
        {
            var security = definitions.Single(s => s.SecurityId == holding.SecurityId);
            var path = AccountCatalog.Path(accounts.Single(a => a.AccountId == holding.AccountId), accounts);
            var units = holding.Units.ToString("F" + security.QuantityPrecision);
            var amount = holding.CarryingAmount.ToString(Currency == "JPY" ? "N0" : "N2");
            Positions.Add($"{path} · {security.Symbol} · {units} units · {Currency} {amount}");
        }
    }
    public static string ResetWarning(JournalRequest? original, long? debit, long? credit, string amount)
    {
        if (original is null)
            return "";
        var hasAmount = JournalAmountInput.TryParse(amount, out var money) && money > 0;
        var affected = original.Lines.Where(line =>
        {
            var account = line.Debit > 0 ? debit : credit;
            return line.Status != 0 && (account.HasValue && account.Value != line.AccountId ||
                hasAmount && money != line.Debit + line.Credit);
        }).Select(line => line.Order).Order().ToArray();
        return affected.Length == 0 ? "" : $"Saving will reset {(affected.Length == 1 ? "posting" : "postings")} {string.Join(", ", affected)} to Uncleared.";
    }
    public async Task<string> SaveAsync(HoldingAction action, SecurityEntity security, long debit, long credit,
        string units, string amount, DateTime date, string description, JournalRequest? original)
    {
        if (!JournalAmountInput.TryParse(units, out var quantity, security.QuantityPrecision) || !JournalAmountInput.TryParse(amount, out var money))
            return "Enter exact units and carrying amount at the supported precision.";
        var result = await Service.SaveAsync(new(action, security.SecurityId, security.QuantityPrecision, debit, credit,
            quantity, money, DateOnly.FromDateTime(date), description), original);
        Saved = result.Value;
        return result.Message;
    }
}
