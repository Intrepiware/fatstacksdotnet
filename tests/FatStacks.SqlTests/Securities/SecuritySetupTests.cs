using FatStacks.Infrastructure.Books;
using FatStacks.Infrastructure.Securities;
using FatStacks.SqlTests.Fixtures;
using FatStacks.SqlTests.Journal;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.SqlTests.Securities;

[TestClass]
public class SecuritySetupTests
{
    [TestMethod]
    public async Task CurrencyChangeAndFirstSaveSerialize()
    {
        await using var fixture = await BookDatabaseFixture.CreateAsync();
        await JournalWriteTests.SeedAsync(fixture);
        var settings = new BookSettingsService { Database = new(fixture.Settings) };
        var save = JournalWriteTests.Service(fixture.Settings).SaveAsync(JournalWriteTests.Draft(1, 2, 10));
        var change = settings.SaveAsync("Book", "EUR", "UTC");
        await Task.WhenAll(save, change);
        Assert.AreNotEqual(save.Result.IsSuccess, change.Result.IsSuccess);
        if (save.Result.IsSuccess)
        {
            var entry = save.Result.Value!.Entry;
            Assert.IsTrue((await JournalWriteTests.Service(fixture.Settings).DeleteAsync(new(1, entry.EntryId!.Value, entry.Version!, entry.OriginalLines))).IsSuccess);
            Assert.IsFalse((await settings.SaveAsync("Book", "JPY", "UTC")).IsSuccess);
        }
    }
    [TestMethod]
    public async Task DefinitionsKeepIdentityAndRejectDuplicateOrMissingMetadata()
    {
        await using var fixture = await BookDatabaseFixture.CreateAsync();
        await fixture.InitializeAsync();
        var definitions = new SecurityService { Database = new(fixture.Settings) };
        var created = await definitions.SaveAsync(null, "ABC", "Example", 6);
        Assert.IsTrue(created.IsSuccess);
        Assert.IsFalse((await definitions.SaveAsync(null, "ABC", "Another", 0)).IsSuccess);
        Assert.IsFalse((await definitions.SaveAsync(null, "DEF", " ", 0)).IsSuccess);
        Assert.AreEqual(created.Value, (await definitions.SaveAsync(created.Value, "DEF", "Renamed", 8)).Value);
    }
}
