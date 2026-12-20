using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Autofac;
using FatStacks.Core.Connections;
using FatStacks.Core.Journal;
using FatStacks.Desktop.Composition;
using FatStacks.Desktop.ViewModels;
using FatStacks.Desktop.Views;
using FatStacks.Infrastructure.Persistence;
using FatStacks.SqlTests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.WindowsChecks;

[TestClass]
[DoNotParallelize]
public class HoldingEditorTests
{
    private static void PumpUntil(Func<bool> completed)
    {
        var timeout = System.Diagnostics.Stopwatch.StartNew();
        while (!completed() && timeout.Elapsed < TimeSpan.FromSeconds(15))
        {
            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { },
                System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Thread.Sleep(10);
        }
    }

    [STATestMethod]
    public void ClosingDuringLoadCancelsReadBeforeOpeningAnotherBook()
    {
        var (sessions, session) = RegisterJourneyTests.OpenAsync().GetAwaiter().GetResult();
        var pending = new TaskCompletionSource<IReadOnlyList<FatStacks.Core.Accounts.AccountRecord>>();
        var accounts = new RegisterJourneyTests.Accounts { PendingList = pending.Task };
        var builder = new ContainerBuilder();
        builder.RegisterModule(new BookScopeModule(session));
        builder.RegisterInstance(accounts).As<FatStacks.Core.Accounts.IAccountService>();
        using var scope = builder.Build();
        var model = scope.Resolve<HoldingEntryViewModel>();
        var window = new HoldingEntryWindow(model, null);
        window.Show();
        PumpUntil(() => window.IsLoaded);
        window.Close();
        var next = sessions.SwitchAsync(session.Profile with
        {
            ProfileId = Guid.NewGuid()
        },
            () => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true)).GetAwaiter().GetResult();
        Assert.IsTrue(next.IsSuccess);
        pending.SetResult([new(1, 1, null, "Old account", 6, 3, new(2020, 1, 1), null)]);
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { },
            System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Assert.IsEmpty(model.Accounts);
        Assert.AreEqual("", ((TextBlock)window.FindName("Feedback")).Text);
        Assert.IsFalse(((Button)window.FindName("Save")).IsEnabled);
    }

    [STATestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void HoldingDateAndFinancialAmendmentThroughDialog(bool amend, bool changeAccount)
    {
        var book = Task.Run(BookDatabaseFixture.CreateAsync).GetAwaiter().GetResult();
        try
        {
            Task.Run(async () =>
            {
                await book.InitializeAsync();
                await book.ExecuteAsync("""
                    INSERT dbo.Security(BookId,Symbol,Name,QuantityPrecision) VALUES(1,'TEST','Test',6);
                    INSERT dbo.Account(BookId,Name,AccountTypeId,DisplayGroupId,OpenDate)
                    VALUES(1,'Investment',6,3,'20000101'),(1,'Equity',9,5,'20000101'),(1,'Other investment',6,3,'20000101');
                    """);
            }).GetAwaiter().GetResult();
            using var session = new BookSession(new(Guid.NewGuid(), "Editor", book.Settings), new(Guid.NewGuid(), "Book", "USD", "UTC"));
            var builder = new ContainerBuilder();
            builder.RegisterModule(new BookScopeModule(session));
            using var scope = builder.Build();
            var model = scope.Resolve<HoldingEntryViewModel>();
            JournalRequest? original = null;
            if (amend)
            {
                var repository = scope.Resolve<StoredProcedureRepository>();
                var result = Task.Run(() => repository.SaveAsync(new(1, null, null, model.Today, null, null, "", 1,
                    [new(null, null, 1, 1, 100, 0, "USD", 2, 1, 1), new(null, null, 2, 2, 0, 100, "USD", 1)], []))).GetAwaiter().GetResult();
                Assert.IsTrue(result.IsSuccess, result.Message);
                original = result.Value!.Entry;
            }
            var window = new HoldingEntryWindow(model, original);
            Exception? failure = null;
            window.ContentRendered += (_, _) =>
            {
                try
                {
                    var save = (Button)window.FindName("Save");
                    PumpUntil(() => save.IsEnabled);
                    Assert.IsTrue(save.IsEnabled, ((TextBlock)window.FindName("Feedback")).Text);
                    var picker = (DatePicker)window.FindName("Date");
                    var account = (ComboBox)window.FindName("Debit");
                    var amount = (TextBox)window.FindName("Amount");
                    account.SelectedValue = 1L;
                    ((ComboBox)window.FindName("Credit")).SelectedValue = 2L;
                    ((TextBox)window.FindName("Units")).Text = "1";
                    amount.Text = "100";
                    picker.Text = "";
                    Key("+");
                    Assert.AreEqual(model.Today.AddDays(1).ToDateTime(TimeOnly.MinValue), picker.SelectedDate);
                    picker.Text = DateTime.MinValue.ToString("d", CultureInfo.CurrentCulture);
                    Key("-");
                    Assert.AreEqual(DateTime.MinValue, picker.SelectedDate);
                    picker.Text = "invalid";
                    save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.IsNull(model.Saved);
                    Key("T");
                    Assert.AreEqual(model.Today.ToDateTime(TimeOnly.MinValue), picker.SelectedDate);
                    if (amend)
                    {
                        var warning = (TextBlock)window.FindName("ResetWarning");
                        if (changeAccount)
                            account.SelectedValue = 3L;
                        else
                            amount.Text = "120";
                        StringAssert.Contains(warning.Text, changeAccount ? "posting 1 " : "postings 1, 2 ");
                        account.SelectedValue = 1L;
                        amount.Text = "100";
                        Assert.AreEqual("", warning.Text);
                        if (changeAccount)
                            account.SelectedValue = 3L;
                        else
                            amount.Text = "120";
                    }
                    save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    PumpUntil(() => !window.IsVisible);
                    Assert.IsFalse(window.IsVisible, ((TextBlock)window.FindName("Feedback")).Text);
                    void Key(string text)
                    {
                        picker.ApplyTemplate();
                        var input = (DatePickerTextBox)picker.Template.FindName("PART_TextBox", picker);
                        input.Focus();
                        var composition = new TextComposition(InputManager.Current, input, text);
                        input.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
                        {
                            RoutedEvent = TextCompositionManager.PreviewTextInputEvent
                        });
                    }
                }
                catch (Exception ex) { failure = ex; window.Close(); }
            };
            var confirmed = window.ShowDialog();
            if (failure is not null)
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            Assert.IsTrue(confirmed);
            Assert.IsNotNull(model.Saved);
            if (original is not null)
            {
                var expected = original.Lines.Take(changeAccount ? 1 : 2).Select(l => l.LineId!.Value).ToArray();
                CollectionAssert.AreEquivalent(expected, model.Saved.ResetLineIds.ToArray());
                var notice = JournalSaveNotice.Describe(model.Saved, model.Accounts);
                StringAssert.Contains(notice, changeAccount ? "Line 1 (Other investment)" : "Line 1 (Investment)");
                Assert.AreEqual(!changeAccount, notice.Contains("Line 2 (Equity)", StringComparison.Ordinal));
            }
        }
        finally { Task.Run(async () => await book.DisposeAsync()).GetAwaiter().GetResult(); }
    }
}
