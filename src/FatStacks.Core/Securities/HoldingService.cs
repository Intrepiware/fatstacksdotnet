using FatStacks.Core.Accounts;
using FatStacks.Core.Connections;
using FatStacks.Core.Contracts;
using FatStacks.Core.Journal;

namespace FatStacks.Core.Securities;

public enum HoldingAction : byte
{
    Opening = 1, Transfer = 2
}

public sealed record HoldingDraft(HoldingAction Action, long SecurityId, byte Precision, long DebitAccount,
    long CreditAccount, decimal Units, decimal CarryingAmount, DateOnly Date, string Description);

public sealed class HoldingService
{
    public required BookSession Session
    {
        private get; init;
    }
    public required IAccountService AccountService
    {
        private get; init;
    }
    public required IJournalStore Store
    {
        private get; init;
    }
    public async Task<OperationResult<JournalSaveResult>> SaveAsync(HoldingDraft draft, JournalRequest? original = null)
    {
        using var write = Session.BeginWrite();
        if (!Enum.IsDefined(draft.Action) || !SecurityValidation.ValidQuantity(draft.Units, draft.Precision) ||
            draft.DebitAccount == draft.CreditAccount)
            return OperationResult<JournalSaveResult>.Fail("Check the quantity, declared precision and accounts.", Outcome.ValidationFailure);
        var all = await AccountService.ListAsync();
        var transfer = draft.Action == HoldingAction.Transfer;
        if (!all.Any(a => a.AccountId == draft.DebitAccount && a.TypeId == 6) ||
            !all.Any(a => a.AccountId == draft.CreditAccount && a.TypeId == (transfer ? 6 : 9)))
            return OperationResult<JournalSaveResult>.Fail("Choose an investment account and an eligible offset account.", Outcome.ValidationFailure);
        var currency = Session.Book.CurrencyCode;
        JournalLine Line(bool debit)
        {
            var old = original?.Lines.Single(l => (l.Debit > 0) == debit);
            return new(old?.LineId, old?.Version, debit ? draft.DebitAccount : draft.CreditAccount,
                old?.Order ?? (debit ? 1 : 2), debit ? draft.CarryingAmount : 0, debit ? 0 : draft.CarryingAmount,
                currency, old?.Status ?? 0, debit || transfer ? draft.SecurityId : null, debit ? draft.Units : transfer ? -draft.Units : null);
        }
        var request = new JournalRequest(1, original?.EntryId, original?.Version, draft.Date, original?.BankPostingDate,
            original?.Payee, draft.Description, (byte)draft.Action, [Line(true), Line(false)], original?.OriginalLines ?? []);
        var errors = JournalValidation.ValidateFields(request, currency, all, original?.Lines, ordinary: false);
        return errors.Count > 0 ? new(Outcome.ValidationFailure, Message: errors[0].Message, Errors: errors) : await Store.SaveAsync(request);
    }
}
