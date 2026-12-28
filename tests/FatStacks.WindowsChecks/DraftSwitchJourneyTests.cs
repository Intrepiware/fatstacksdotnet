using System.Runtime.InteropServices;
using System.Windows.Automation;
using FatStacks.Core.Calendar;
using FatStacks.Core.Connections;
using FatStacks.Infrastructure.Configuration;
using FatStacks.Infrastructure.Persistence;
using FatStacks.SqlTests.Fixtures;
using FatStacks.WindowsChecks.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.WindowsChecks;

[TestClass]
[DoNotParallelize]
public class DraftSwitchJourneyTests
{
    [TestMethod]
    [DataRow("Save", false)]
    [DataRow("Discard", false)]
    [DataRow("Cancel", true)]
    [DataRow("Failed save", true)]
    public async Task LeavingEditorResolvesOriginalBookDraft(string choice, bool disconnect)
    {
        await using var first = await BookDatabaseFixture.CreateAsync();
        await first.InitializeAsync();
        await using var second = await BookDatabaseFixture.CreateAsync();
        await second.InitializeAsync("EUR");
        await first.ExecuteAsync("""
            INSERT dbo.Account(BookId,Name,AccountTypeId,DisplayGroupId,OpenDate)
            VALUES(1,'Bank',1,1,'20000101'),(1,'Equity',9,5,'20000101')
            """);
        var repo = new StoredProcedureRepository { Database = new(first.Settings) };
        var entry = await repo.SaveAsync(new(1, null, null, new BookCalendar("UTC").Today, null, null, "Original", 0,
            [new(null, null, 1, 1, 10, 0, "USD"), new(null, null, 2, 2, 0, 10, "USD")], []));
        Assert.IsTrue(entry.IsSuccess);
        using var desktop = new DesktopFixture();
        var profiles = new ProfileStore(desktop.ProfilePath) { Protector = new WindowsSecretProtector() };
        var a = new ConnectionProfile(Guid.NewGuid(), "First book", first.Settings);
        var b = new ConnectionProfile(Guid.NewGuid(), "Second book", second.Settings);
        Assert.IsTrue((await profiles.SaveAsync(new(1, [a, b], a.ProfileId))).IsSuccess);
        await desktop.StartAsync();
        await desktop.WaitTextAsync("RegisterCount", "1 shown");
        var row = await desktop.WaitForDescendantAsync("RegisterGrid",
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem));
        ((SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        await desktop.InvokeAsync("EditJournal");
        await desktop.SetAsync("JournalDescription", "Amended");
        if (choice == "Failed save")
            await first.ExecuteAsync("UPDATE dbo.JournalEntry SET UpdateDate = SYSUTCDATETIME()");
        (await desktop.WaitEnabledAsync("JournalDescription")).SetFocus();
        PressBookShortcut(disconnect);
        if (!disconnect)
        {
            await desktop.SelectProfileAsync("Second book");
            await desktop.InvokeAsync("OpenProfile");
        }
        // Standard Win32 message-box IDs are IDYES, IDNO and IDCANCEL.
        await desktop.InvokeAsync(choice switch
        {
            "Cancel" => "2",
            "Discard" => "7",
            _ => "6"
        });
        if (disconnect)
        {
            await desktop.WaitEnabledAsync("JournalDescription");
            await desktop.WaitValueAsync("JournalDescription", "Amended");
            await desktop.WaitTextAsync("ActiveProfile", "First book");
            if (choice == "Failed save")
                await desktop.WaitTextAsync("JournalStatus", "changed");
        }
        else
            await desktop.WaitTextAsync("ActiveProfile", "Second book");
        Assert.AreEqual(choice == "Save" ? "Amended" : "Original", (await repo.LoadAsync(entry.Value!.Entry.EntryId!.Value))!.Description);
        await using var db = new BookDatabase(second.Settings).CreateContext();
        Assert.AreEqual(0, await db.JournalEntries.CountAsync());
    }

    private static void PressBookShortcut(bool disconnect)
    {
        const byte control = 0x11, shift = 0x10;
        var key = disconnect ? (byte)'D' : (byte)'O';
        KeyEvent(control, 0, 0, UIntPtr.Zero);
        if (disconnect)
            KeyEvent(shift, 0, 0, UIntPtr.Zero);
        KeyEvent(key, 0, 0, UIntPtr.Zero);
        KeyEvent(key, 0, 2, UIntPtr.Zero);
        if (disconnect)
            KeyEvent(shift, 0, 2, UIntPtr.Zero);
        KeyEvent(control, 0, 2, UIntPtr.Zero);
    }

    [DllImport("user32.dll", EntryPoint = "keybd_event")]
    private static extern void KeyEvent(byte key, byte scanCode, uint flags, UIntPtr extraInfo);
}
