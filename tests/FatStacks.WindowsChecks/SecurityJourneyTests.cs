using System.Windows.Automation;
using FatStacks.Core.Connections;
using FatStacks.Infrastructure.Configuration;
using FatStacks.Infrastructure.Persistence;
using FatStacks.Infrastructure.Securities;
using FatStacks.SqlTests.Fixtures;
using FatStacks.WindowsChecks.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.WindowsChecks;

[TestClass]
[DoNotParallelize]
public sealed class SecurityJourneyTests
{
    [TestMethod]
    public async Task DefineOpenTransferAndCheckLockedCurrency()
    {
        if (!OperatingSystem.IsWindows() || !Environment.UserInteractive)
            Assert.Inconclusive("Interactive Windows desktop required.");
        await using var book = await BookDatabaseFixture.CreateAsync();
        await book.InitializeAsync();
        await book.ExecuteAsync("""
            INSERT dbo.Account(BookId,Name,AccountTypeId,DisplayGroupId,OpenDate)
            VALUES(1,'First',6,3,'20000101'),(1,'Second',6,3,'20000101'),(1,'Equity',9,5,'20000101')
            """);
        using var desktop = new DesktopFixture();
        var profile = new ConnectionProfile(Guid.NewGuid(), "Holdings journey", book.Settings);
        var profiles = new ProfileStore(desktop.ProfilePath) { Protector = new WindowsSecretProtector() };
        Assert.IsTrue((await profiles.SaveAsync(new(1, [profile], profile.ProfileId))).IsSuccess);
        await desktop.StartAsync();
        await desktop.WaitEnabledAsync("BookMenu");

        async Task OpenAsync(string id)
        {
            var menu = await desktop.WaitEnabledAsync("BookMenu");
            ((ExpandCollapsePattern)menu.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Expand();
            await desktop.InvokeAsync(id);
            await desktop.WaitEnabledAsync("Save");
        }
        async Task SelectAsync(string id, string name)
        {
            var box = await desktop.WaitEnabledAsync(id);
            var expand = (ExpandCollapsePattern)box.GetCurrentPattern(ExpandCollapsePattern.Pattern);
            expand.Expand();
            var listItem = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem);
            var named = new PropertyCondition(AutomationElement.NameProperty, name);
            await desktop.WaitForDescendantAsync(id, listItem, $"A selectable choice for '{name}'");
            var choices = box.FindAll(TreeScope.Descendants, listItem).Cast<AutomationElement>().ToArray();
            var item = choices.FirstOrDefault(choice =>
                choice.Current.Name == name || choice.FindFirst(TreeScope.Descendants, named) is not null);
            Assert.IsNotNull(item, $"Expected '{name}' in {id}. Available items: {string.Join(", ", choices.Select(choice => choice.Current.Name))}.");
            ((SelectionItemPattern)item.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
            if (expand.Current.ExpandCollapseState == ExpandCollapseState.Expanded)
                expand.Collapse();
        }

        await OpenAsync("SecuritySetup");
        await desktop.SetAsync("Symbol", "ABC");
        await desktop.SetAsync("SecurityName", "Example");
        await SelectAsync("Precision", "6");
        await desktop.InvokeAsync("Save");

        async Task PostAsync(string action, string debit, string credit, string units, string amount)
        {
            await OpenAsync("Holdings");
            await SelectAsync("ActionBox", action);
            await SelectAsync("Debit", debit);
            await SelectAsync("Credit", credit);
            await desktop.SetAsync("Units", units);
            await desktop.SetAsync("Amount", amount);
            await desktop.InvokeAsync("Save");
            await desktop.WaitEnabledAsync("BookMenu");
        }
        await PostAsync("Opening", "First", "Equity", "1.234567", "100");
        await PostAsync("Transfer", "Second", "First", "0.234567", "20");
        await OpenAsync("BookSettings");
        Assert.IsFalse((await desktop.WaitAsync("Currency")).Current.IsEnabled);
        await desktop.WaitTextAsync("Feedback", "Currency is fixed");
        var holdings = await new HoldingQuery { Database = new BookDatabase(book.Settings) }.ListAsync();
        CollectionAssert.AreEqual(new[] { (1m, 80m), (.234567m, 20m) }, holdings.Select(h => (h.Units, h.CarryingAmount)).ToArray());
    }
}
