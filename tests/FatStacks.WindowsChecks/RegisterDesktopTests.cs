using System.Windows.Automation;
using FatStacks.Core.Connections;
using FatStacks.Infrastructure.Configuration;
using FatStacks.SqlTests.Fixtures;
using FatStacks.WindowsChecks.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.WindowsChecks;

[TestClass]
[DoNotParallelize]
public sealed class RegisterDesktopTests
{
    [TestMethod]
    public async Task SelectingScrolledPostingKeepsItVisibleWhenDetailsOpen()
    {
        if (!OperatingSystem.IsWindows() || !Environment.UserInteractive)
            Assert.Inconclusive("Interactive Windows desktop required.");

        await using var book = await BookDatabaseFixture.CreateAsync();
        await book.InitializeAsync();
        await book.ExecuteAsync("""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            INSERT dbo.Account(BookId,Name,AccountTypeId,DisplayGroupId,OpenDate)
            VALUES(1,'Bank',1,1,'20000101'),(1,'Equity',9,5,'20000101');
            DECLARE @i int=1, @entry bigint;
            WHILE @i <= 120
            BEGIN
                INSERT dbo.JournalEntry(BookId,AccountingDate,Description,EntryKind)
                VALUES(1,CONVERT(date,SYSUTCDATETIME()),CONCAT('Posting ',@i),0);
                SET @entry=SCOPE_IDENTITY();
                INSERT dbo.JournalEntryLine(JournalEntryId,AccountId,LineOrder,Debit,Credit)
                VALUES(@entry,1,1,1,0),(@entry,2,2,0,1);
                SET @i+=1;
            END;
            COMMIT;
            """);
        using var desktop = new DesktopFixture();
        var profile = new ConnectionProfile(Guid.NewGuid(), "Scrolling", book.Settings);
        Assert.IsTrue((await new ProfileStore(desktop.ProfilePath, new WindowsSecretProtector())
            .SaveAsync(new(1, [profile], profile.ProfileId))).IsSuccess);
        await desktop.StartAsync();
        await desktop.WaitTextAsync("RegisterStatus", "120 transactions shown");
        var grid = await desktop.WaitAsync("RegisterGrid");
        var scroll = (ScrollPattern)grid.GetCurrentPattern(ScrollPattern.Pattern);
        scroll.SetScrollPercent(ScrollPattern.NoScroll, 60);
        var rows = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem);
        var bottom = grid.FindAll(TreeScope.Children, rows).Cast<AutomationElement>()
            .Where(x => !x.Current.IsOffscreen && !x.Current.BoundingRectangle.IsEmpty &&
                x.Current.BoundingRectangle.Bottom <= grid.Current.BoundingRectangle.Bottom)
            .OrderBy(x => x.Current.BoundingRectangle.Bottom).Last();
        var button = bottom.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
        var id = button.Current.AutomationId;
        ((SelectionItemPattern)bottom.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        var link = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink);
        for (var i = 0; i < 150; i++)
        {
            if (desktop.Find("EntryDetails")?.FindFirst(TreeScope.Descendants, link) is not null &&
                desktop.Find(id) is { } marker && !marker.Current.IsOffscreen &&
                grid.Current.BoundingRectangle.Contains(marker.Current.BoundingRectangle))
                return;
            await Task.Delay(100);
        }
        Assert.Fail("Opening posting details scrolled the selected transaction out of the register.");
    }

    [TestMethod]
    public async Task SearchClosedAccountLinkAndRefreshWorkThroughTheRegister()
    {
        if (!OperatingSystem.IsWindows() || !Environment.UserInteractive)
            Assert.Inconclusive("Interactive Windows desktop required.");

        await using var book = await BookDatabaseFixture.CreateAsync();
        await book.InitializeAsync();
        await book.ExecuteAsync("""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DECLARE @today date = CONVERT(date, SYSUTCDATETIME());
            INSERT dbo.Account(BookId, Name, AccountTypeId, DisplayGroupId, OpenDate, CloseDate)
            VALUES (1, N'Synthetic Bank', 1, 1, DATEADD(day, -120, @today), NULL),
                   (1, N'Closed counter', 9, 5, DATEADD(day, -120, @today), @today);
            INSERT dbo.JournalEntry(BookId, AccountingDate, Description, EntryKind)
            VALUES (1, DATEADD(day, -1, @today), N'Register walkthrough', 0);
            DECLARE @entry bigint = SCOPE_IDENTITY();
            INSERT dbo.JournalEntryLine(JournalEntryId, AccountId, LineOrder, Debit, Credit)
            SELECT @entry, AccountId, CASE WHEN AccountTypeId = 1 THEN 1 ELSE 2 END,
                   CASE WHEN AccountTypeId = 1 THEN 25 ELSE 0 END,
                   CASE WHEN AccountTypeId = 1 THEN 0 ELSE 25 END
            FROM dbo.Account;
            COMMIT;
            """);

        using var desktop = new DesktopFixture();
        var store = new ProfileStore(desktop.ProfilePath, new WindowsSecretProtector());
        var profile = new ConnectionProfile(Guid.NewGuid(), "Register walkthrough", book.Settings);
        Assert.IsTrue((await store.SaveAsync(new(1, [profile], profile.ProfileId))).IsSuccess);
        await desktop.StartAsync();
        await desktop.WaitTextAsync("RegisterStatus", "1 transactions shown");

        await desktop.SetAsync("RegisterSearch", "no match");
        await desktop.WaitTextAsync("RegisterStatus", "0 transactions shown");
        await desktop.SetAsync("RegisterSearch", "CLOSED COUNTER");
        await desktop.WaitTextAsync("RegisterStatus", "1 transactions shown");

        var row = await WaitForDescendantAsync("RegisterGrid", new PropertyCondition(
            AutomationElement.ControlTypeProperty, ControlType.DataItem));
        ((SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        var closedLink = await WaitForDetailLinkAsync("Closed counter");
        var selectedEntry = (await desktop.WaitAsync("SelectedJournalEntry")).Current.Name;
        Assert.IsFalse(string.IsNullOrWhiteSpace(selectedEntry));
        ((InvokePattern)closedLink.GetCurrentPattern(InvokePattern.Pattern)).Invoke();

        await desktop.WaitTextAsync("RegisterAccountTitle", "Closed counter");
        await desktop.WaitValueAsync("RegisterSearch", "");
        await desktop.WaitTextAsync("SelectedJournalEntry", selectedEntry);
        await WaitForDetailLinkAsync("Closed counter");
        await book.ExecuteAsync("UPDATE dbo.Account SET Name = N'Renamed counter' WHERE Name = N'Closed counter';");
        await desktop.InvokeAsync("RefreshRegister");
        await desktop.WaitTextAsync("RegisterAccountTitle", "Renamed counter");
        await desktop.WaitTextAsync("SelectedJournalEntry", selectedEntry);
        // The detail link reappears with the new name only if refresh restores the selected entry.
        await WaitForDetailLinkAsync("Renamed counter");

        Task<AutomationElement> WaitForDetailLinkAsync(string name) => WaitForDescendantAsync("EntryDetails",
            new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink),
                new PropertyCondition(AutomationElement.NameProperty, name)));

        async Task<AutomationElement> WaitForDescendantAsync(string parentId, Condition condition)
        {
            for (var i = 0; i < 150; i++)
            {
                var child = desktop.Find(parentId)?.FindFirst(TreeScope.Descendants, condition);
                if (child is not null)
                    return child;
                await Task.Delay(100);
            }

            var status = desktop.Find("RegisterStatus")?.Current.Name;
            throw new AssertFailedException($"The expected control did not appear in {parentId}. Register status: '{status}'.");
        }
    }
}
