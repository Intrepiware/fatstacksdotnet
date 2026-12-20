using FatStacks.Core.Journal;
using FatStacks.Core.Connections;
using FatStacks.Core.Securities;
using FatStacks.Infrastructure.Accounts;
using FatStacks.Infrastructure.Books;
using FatStacks.Infrastructure.Securities;
using FatStacks.Infrastructure.Persistence;
using FatStacks.SqlTests.Fixtures;
using FatStacks.SqlTests.Journal;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.SqlTests.Securities;

[TestClass]
public class HoldingTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task HoldingAmendmentReturnsOnlyCommittedFinancialResets(bool changeAccount)
    {
        await using var fixture = await BookDatabaseFixture.CreateAsync();
        await fixture.InitializeAsync();
        await fixture.ExecuteAsync("""
            INSERT dbo.Security(BookId,Symbol,Name,QuantityPrecision) VALUES(1,'ABC','Example',6);
            INSERT dbo.Account(BookId,Name,AccountTypeId,DisplayGroupId,OpenDate)
            VALUES(1,'First',6,3,'20000101'),(1,'Equity',9,5,'20000101'),(1,'Second',6,3,'20000101');
            """);
        var database = new BookDatabase(fixture.Settings);
        var store = new StoredProcedureRepository { Database = database };
        var day = new DateOnly(2026, 11, 29);
        var original = await store.SaveAsync(new(1, null, null, day, null, null, "", 1,
            [new(null, null, 1, 1, 100, 0, "USD", 2, 1, 1), new(null, null, 2, 2, 0, 100, "USD", 1)], []));
        Assert.IsTrue(original.IsSuccess, original.Message);
        using var session = new BookSession(new(Guid.NewGuid(), "Book", fixture.Settings), new(Guid.NewGuid(), "Book", "USD", "UTC"));
        var service = new HoldingService { Session = session, Store = store, AccountService = new AccountService { Database = database } };
        var entry = original.Value!.Entry;
        var result = await service.SaveAsync(new(HoldingAction.Opening, 1, 6, changeAccount ? 3 : 1, 2, 1,
            changeAccount ? 100 : 120, day, ""), entry);
        Assert.IsTrue(result.IsSuccess, result.Message);
        CollectionAssert.AreEquivalent(entry.Lines.Take(changeAccount ? 1 : 2).Select(l => l.LineId!.Value).ToArray(),
            result.Value!.ResetLineIds.ToArray());
        var saved = await store.LoadAsync(entry.EntryId!.Value);
        Assert.AreEqual((byte)0, saved!.Lines[0].Status);
        Assert.AreEqual((byte)(changeAccount ? 1 : 0), saved.Lines[1].Status);
    }

    [TestMethod]
    [DataRow("USD", 2)]
    [DataRow("EUR", 2)]
    [DataRow("JPY", 0)]
    public async Task TypedOpeningEnforcesIndependentScalesAndPermanentLocks(string currency, int digits)
    {
        await using var fixture = await BookDatabaseFixture.CreateAsync();
        await fixture.InitializeAsync(currency);
        await fixture.ExecuteAsync("INSERT dbo.Account(BookId,Name,AccountTypeId,DisplayGroupId,OpenDate) VALUES(1,'Broker',6,3,'20000101'),(1,'Equity',9,5,'20000101')");
        var db = new BookDatabase(fixture.Settings);
        var definitions = new SecurityService { Database = db };
        var definition = await definitions.SaveAsync(null, "ABC", "Example", 6);
        Assert.IsTrue(definition.IsSuccess);
        var repository = new StoredProcedureRepository { Database = db };
        using var session = new BookSession(new(Guid.NewGuid(), "Fixture", fixture.Settings), new(Guid.NewGuid(), "Book", currency, "UTC"));
        var service = new HoldingService { Session = session, AccountService = new AccountService { Database = db }, Store = repository };
        decimal amount = digits == 0 ? 100m : 100.01m;
        var draft = new HoldingDraft(HoldingAction.Opening, definition.Value, 6, 1, 2, 1.234567m, amount, new(2026, 11, 28), "Opening");
        Assert.IsFalse((await service.SaveAsync(draft with
        {
            CarryingAmount = amount + .001m
        })).IsSuccess);
        Assert.IsFalse((await service.SaveAsync(draft with
        {
            Units = .0000001m
        })).IsSuccess);
        var result = await service.SaveAsync(draft);
        Assert.IsTrue(result.IsSuccess, result.Message);
        var entry = result.Value!.Entry;
        Assert.AreEqual(draft.Units, entry.Lines[0].Quantity);
        var wrongCurrency = currency == "EUR" ? "USD" : "EUR";
        Assert.IsFalse((await repository.SaveAsync(entry with
        {
            Lines = entry.Lines.Select(l => l with { CurrencyCode = wrongCurrency }).ToArray()
        })).IsSuccess);
        Assert.IsTrue((await repository.DeleteAsync(new(1, entry.EntryId!.Value, entry.Version!, entry.OriginalLines))).IsSuccess);
        Assert.IsFalse((await new BookSettingsService { Database = db }.SaveAsync("Book", wrongCurrency, "UTC")).IsSuccess);
        Assert.IsFalse((await definitions.SaveAsync(definition.Value, "ABC", "Rename", 4)).IsSuccess);
        Assert.IsTrue((await definitions.SaveAsync(definition.Value, "DEF", "Renamed", 6)).IsSuccess);
    }

    [TestMethod]
    public async Task OpeningAndTransferConservePositionsAndProtectLaterHistory()
    {
        await using var fixture = await BookDatabaseFixture.CreateAsync();
        await JournalWriteTests.SeedAsync(fixture);
        await fixture.ExecuteAsync("INSERT dbo.Security(BookId,Symbol,Name,QuantityPrecision) VALUES(1,'ABC','Example',6); INSERT dbo.Account(BookId,Name,AccountTypeId,DisplayGroupId,OpenDate) VALUES(1,'First',6,3,'20000101'),(1,'Second',6,3,'20000101')");
        var repository = new StoredProcedureRepository { Database = new(fixture.Settings) };
        var draft = JournalWriteTests.Draft(6, 2, 100);
        var opening = draft with
        {
            EntryKind = 1,
            Lines = [draft.Lines[0] with { SecurityId = 1, Quantity = 1.234567m, Status = 2 }, draft.Lines[1] with { Status = 1 }]
        };
        var result = await repository.SaveAsync(opening);
        Assert.IsTrue(result.IsSuccess, result.Message);
        var saved = result.Value!.Entry;
        var definitions = new FatStacks.Infrastructure.Securities.SecurityService { Database = new(fixture.Settings) };
        Assert.IsFalse((await definitions.SaveAsync(1, "ABC", "Example", 5)).IsSuccess);
        var transfer = draft with
        {
            EntryKind = 2,
            AccountingDate = draft.AccountingDate.AddDays(1),
            Lines = [
            new(null,null,7,1,20,0,"USD",0,1,.234567m), new(null,null,6,2,0,20,"USD",0,1,-.234567m)]
        };
        Assert.IsFalse((await repository.SaveAsync(transfer with
        {
            AccountingDate = draft.AccountingDate.AddDays(-1)
        })).IsSuccess);
        Assert.IsTrue((await repository.SaveAsync(transfer)).IsSuccess);
        foreach (var (units, money) in new[] { (1.1m, 40m), (1m, 70m), (.5m, 80m), (.5m, 81m) })
        {
            var excessive = transfer with
            {
                Lines = [
                transfer.Lines[0] with { Quantity = units, Debit = money },
                transfer.Lines[1] with { Quantity = -units, Credit = money }]
            };
            Assert.IsFalse((await repository.SaveAsync(excessive)).IsSuccess);
        }
        var holdings = await new FatStacks.Infrastructure.Securities.HoldingQuery { Database = new(fixture.Settings) }.ListAsync();
        CollectionAssert.AreEqual(new[] { (1m, 80m), (.234567m, 20m) }, holdings.Select(h => (h.Units, h.CarryingAmount)).ToArray());
        Assert.IsFalse((await repository.SaveAsync(saved with
        {
            Lines = [saved.Lines[0] with { Quantity = .2m }, saved.Lines[1]]
        })).IsSuccess);
        Assert.IsFalse((await repository.DeleteAsync(new(1, saved.EntryId!.Value, saved.Version!, saved.OriginalLines))).IsSuccess);
        var amended = await repository.SaveAsync(saved with
        {
            Lines = [saved.Lines[0] with { Quantity = 2 }, saved.Lines[1]]
        });
        Assert.IsTrue(amended.IsSuccess);
        CollectionAssert.AreEqual(new[] { saved.Lines[0].LineId!.Value }, amended.Value!.ResetLineIds.ToArray());
        var reloaded = await repository.LoadAsync(saved.EntryId.Value);
        CollectionAssert.AreEqual(new byte[] { 0, 1 }, reloaded!.Lines.Select(l => l.Status).ToArray());
    }
}
