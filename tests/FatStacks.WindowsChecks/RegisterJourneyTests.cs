using System.IO;
using FatStacks.Core.Accounts;
using FatStacks.Core.Connections;
using FatStacks.Core.Contracts;
using FatStacks.Core.Register;
using FatStacks.Core.Reconciliation;
using FatStacks.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace FatStacks.WindowsChecks;

[TestClass]
public sealed class RegisterJourneyTests
{
    [TestMethod]
    public async Task ClosingAccountsDiscardsLateResultsAfterSwitchingBooks()
    {
        var (sessions, first) = await OpenAsync();
        var late = new TaskCompletionSource<IReadOnlyList<AccountRecord>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var accounts = new Accounts { PendingList = late.Task, IgnoreCancellation = true };
        var model = new AccountSetupViewModel { Session = first, Accounts = accounts };
        using var dialog = new CancellationTokenSource();
        var load = model.LoadAsync(dialog.Token);
        Assert.IsTrue(model.Busy && model.CanClose);
        dialog.Cancel();
        Assert.IsTrue(accounts.ListToken.IsCancellationRequested);
        Assert.IsFalse(first.Reads.IsCancellationRequested);
        var next = await sessions.SwitchAsync(first.Profile with
        {
            ProfileId = Guid.NewGuid()
        },
            () => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        Assert.IsTrue(next.IsSuccess);
        using var second = next.Value!;
        late.SetResult(await new Accounts().ListAsync());
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => load);
        Assert.IsEmpty(model.Records);
        Assert.IsEmpty(model.VisibleAccounts);
        var current = new AccountSetupViewModel { Session = second, Accounts = new Accounts() };
        await current.LoadAsync();
        Assert.HasCount(2, current.Records);
    }

    [TestMethod]
    public async Task SessionCancellationStopsAnOpenAccountRead()
    {
        var (sessions, first) = await OpenAsync();
        var accounts = new Accounts { PendingList = new TaskCompletionSource<IReadOnlyList<AccountRecord>>().Task };
        var model = new AccountSetupViewModel { Session = first, Accounts = accounts };
        var load = model.LoadAsync();
        await sessions.DisconnectAsync(() => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => load.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.IsTrue(accounts.ListToken.IsCancellationRequested);
        Assert.IsEmpty(model.Records);
    }

    [TestMethod]
    public async Task AccountsStayOpenUntilSuccessfulSaveRefreshesTheList()
    {
        var (_, first) = await OpenAsync();
        using var session = first;
        var accounts = new Accounts();
        var model = new AccountSetupViewModel { Session = session, Accounts = accounts };
        await model.LoadAsync();
        model.Name = "New bank";
        var refresh = new TaskCompletionSource<IReadOnlyList<AccountRecord>>(TaskCreationOptions.RunContinuationsAsynchronously);
        accounts.PendingList = refresh.Task;

        var save = model.SaveAsync();
        Assert.IsNotNull(accounts.Saved);
        Assert.IsFalse(save.IsCompleted);
        Assert.IsTrue(model.Busy);
        Assert.IsFalse(model.CanClose);

        accounts.PendingList = null;
        refresh.SetResult(await accounts.ListAsync());
        Assert.IsTrue(await save.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.AreEqual(accounts.Saved.AccountId, model.Selected?.AccountId);
        Assert.IsTrue(model.CanClose && model.Idle);
    }

    [TestMethod]
    public async Task InvestmentOnlyBookCanBeReachedFromEmptyBanksTab()
    {
        var (sessions, session) = await OpenAsync();
        var accounts = new Accounts();
        accounts.Clear();
        using var model = new MainWindowViewModel { Accounts = accounts, Register = new Register(), Session = session, Sessions = sessions };
        await model.RefreshAsync();
        Assert.AreEqual("Create an account to start.", model.Status);
        await accounts.SaveAsync(new(null, null, "Investment", 6, 3, new(2020, 1, 1), null));
        await model.RefreshAsync();
        StringAssert.Contains(model.Status, "another tab");
        model.GroupIndex = 2;
        Assert.AreEqual(1L, model.AccountId);
        Assert.AreEqual("Investment", model.Tree.Single().Label);
    }

    [TestMethod]
    [DataRow(Outcome.Conflict)]
    [DataRow(Outcome.Failed)]
    public async Task RepeatedPostingSelectionSurvivesRefreshAndFailedStatusWrite(Outcome failure)
    {
        var (sessions, session) = await OpenAsync();
        using var owned = session;
        var row = new RegisterRow(10, new(2026, 11, 17), "Two postings", "", null, 10, 10, "Uncleared",
            LineId: 12, EntryVersion: new byte[8], LineVersion: new byte[8]);
        var other = row with
        {
            LineId = 13,
            Status = "Reconciling",
            Balance = 20
        };
        var reader = new Register { Result = new(20, [row, other]) };
        var writer = new FailedReconciliation(failure);
        using var model = new MainWindowViewModel { Accounts = new Accounts(), Register = reader, Session = session, Sessions = sessions, Reconciliation = writer };
        await model.RefreshAsync();
        model.SelectRegisterRow(model.Rows[1]);
        await model.RefreshAsync();
        Assert.AreEqual(13L, model.Selected!.LineId);
        await model.ReconcileAsync(model.Selected, 2);
        Assert.AreEqual(13L, writer.Request!.LineId);
        Assert.AreEqual((byte)2, writer.Request.Status);
        Assert.AreEqual("Refresh the register.", model.TransientStatus);
        Assert.IsTrue(model.IsTransientError);
        Assert.AreEqual("Reconciling", model.Selected.Status);
        Assert.AreEqual(20m, model.Selected.Balance);
        Assert.IsFalse(model.HasSaveNotice);
    }

    [TestMethod]
    public async Task ConfirmedReconciliationUpdatesBothPanesWithoutReloadingTheRegister()
    {
        var (sessions, session) = await OpenAsync();
        using var owned = session;
        var first = new RegisterRow(10, new(2026, 11, 17), "", "", 25, null, 975, "Uncleared",
            LineId: 1, EntryVersion: new byte[8], LineVersion: new byte[8]);
        var sibling = first with
        {
            LineId = 2
        };
        var reader = new Register { Result = new(975, [first, sibling]) };
        var writer = new ConfirmedReconciliation();
        using var model = new MainWindowViewModel { Accounts = new Accounts(), Register = reader, Session = session, Sessions = sessions, Reconciliation = writer };
        await model.RefreshAsync();
        model.SelectRegisterRow(first);
        reader.Fail = true; // A second register read would clear the rows and enter the failure state.
        await model.ReconcileAsync(first, 1);
        Assert.AreEqual(RegisterReadState.Loaded, model.ReadState);
        Assert.AreSame(model.Rows[0], model.Selected);
        Assert.AreEqual("Reconciling", model.Selected!.Status);
        Assert.AreEqual((byte)1, model.Details.Single(line => line.LineId == 1).Status);
        Assert.AreSame(writer.Result.EntryVersion, model.Rows[1].EntryVersion);
        Assert.AreSame(sibling.LineVersion, model.Rows[1].LineVersion);
        Assert.AreSame(writer.Result.LineVersion, model.Rows[0].LineVersion);
        Assert.AreEqual("Uncleared", model.Rows[1].Status);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task PendingReconciliationBlocksAnotherWriteUntilItCompletes(bool succeeds)
    {
        var (sessions, session) = await OpenAsync();
        using var owned = session;
        var first = new RegisterRow(10, new(2026, 11, 17), "", "", 25, null, 975, "Uncleared",
            LineId: 1, EntryVersion: new byte[8], LineVersion: new byte[8]);
        var second = first with
        {
            LineId = 2
        };
        var reader = new Register { Result = new(975, [first, second]) };
        var pending = new TaskCompletionSource<OperationResult<ReconciliationResult>>();
        var writer = new DeferredReconciliation(pending.Task);
        using var model = new MainWindowViewModel { Accounts = new Accounts(), Register = reader, Session = session, Sessions = sessions, Reconciliation = writer };
        await model.RefreshAsync();
        var pendingStates = new List<bool>();
        model.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(model.IsReconciling))
                pendingStates.Add(model.IsReconciling);
        };

        var write = model.ReconcileAsync(first, 1);
        Assert.IsTrue(model.IsReconciling);
        model.SelectRegisterRow(second);
        await model.ReconcileAsync(second, 2);
        Assert.HasCount(1, writer.Requests);

        var newEntryVersion = new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 };
        pending.SetResult(succeeds
            ? OperationResult<ReconciliationResult>.Success(new(newEntryVersion, new byte[8], 1))
            : OperationResult<ReconciliationResult>.Fail("Refresh the register.", Outcome.Conflict));
        await write;
        Assert.IsFalse(model.IsReconciling);
        CollectionAssert.AreEqual(new[] { true, false }, pendingStates);
        Assert.AreEqual(second.LineId, model.Selected!.LineId);
        Assert.AreEqual("Uncleared", model.Selected.Status);

        await model.ReconcileAsync(model.Selected, 2);
        Assert.HasCount(2, writer.Requests);
        Assert.AreEqual(second.LineId, writer.Requests[1].LineId);
        Assert.AreSame(succeeds ? newEntryVersion : second.EntryVersion, writer.Requests[1].EntryVersion);
        Assert.AreEqual("Cleared", model.Selected!.Status);
    }

    private sealed class DeferredReconciliation(Task<OperationResult<ReconciliationResult>> firstResult) : IReconciliationService
    {
        public List<ReconciliationRequest> Requests { get; } = [];

        public Task<OperationResult<ReconciliationResult>> SetAsync(ReconciliationRequest request)
        {
            Requests.Add(request);
            return Requests.Count == 1 ? firstResult : Task.FromResult(OperationResult<ReconciliationResult>.Success(
                new(request.EntryVersion, request.LineVersion, request.Status)));
        }
    }

    [TestMethod]
    public async Task SelectingAnotherEntryPreservesDetailLayoutUntilItsPostingsArrive()
    {
        var (sessions, session) = await OpenAsync();
        using var owned = session;
        var first = new RegisterRow(10, new(2026, 11, 17), "First", "", 25, null, 975, "Uncleared", LineId: 1);
        var next = first with
        {
            EntryId = 11,
            LineId = 3
        };
        var sibling = next with
        {
            LineId = 4
        };
        var reader = new Register { Result = new(975, [first, next, sibling]) };
        using var model = new MainWindowViewModel { Accounts = new Accounts(), Register = reader, Session = session, Sessions = sessions };
        await model.RefreshAsync();
        model.SelectRegisterRow(first);
        var previous = model.Details;
        var pending = new TaskCompletionSource<IReadOnlyList<EntryLine>>();
        reader.DetailResult = pending.Task;
        var loaded = new TaskCompletionSource();
        model.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(model.LoadingDetails) && !model.LoadingDetails)
                loaded.TrySetResult();
        };
        model.SelectRegisterRow(next);
        model.SelectRegisterRow(sibling);
        Assert.IsTrue(model.LoadingDetails);
        Assert.AreSame(previous, model.Details);
        Assert.HasCount(2, previous);
        pending.SetResult([new(3, 1, "Bank", 25, 0, 0, null, null)]);
        await loaded.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(3L, model.Details.Single().LineId);
        Assert.AreSame(sibling, model.Selected);
        Assert.AreEqual(2, reader.DetailReads);
    }

    private sealed class ConfirmedReconciliation : IReconciliationService
    {
        public ReconciliationResult Result { get; } = new([0, 0, 0, 0, 0, 0, 0, 2], [0, 0, 0, 0, 0, 0, 0, 1], 1);
        public Task<OperationResult<ReconciliationResult>> SetAsync(ReconciliationRequest request) =>
            Task.FromResult(OperationResult<ReconciliationResult>.Success(Result));
    }

    private sealed class FailedReconciliation(Outcome failure) : IReconciliationService
    {
        public ReconciliationRequest? Request
        {
            get; private set;
        }
        public Task<OperationResult<ReconciliationResult>> SetAsync(ReconciliationRequest request)
        {
            Request = request;
            return Task.FromResult(OperationResult<ReconciliationResult>.Fail("Refresh the register.", failure));
        }
    }

    [TestMethod]
    public async Task AccountSetupInitializesOpenDateAndBlocksSaveUntilAccountsLoad()
    {
        var (_, session) = await OpenAsync();
        using var ownedSession = session;
        var pending = new TaskCompletionSource<IReadOnlyList<AccountRecord>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var accounts = new Accounts { PendingList = pending.Task };
        var model = new AccountSetupViewModel { Accounts = accounts, Session = session };

        var load = model.LoadAsync();
        Assert.IsFalse(model.Idle);
        var today = new FatStacks.Core.Calendar.BookCalendar(session.Book.TimeZoneId).Today;
        Assert.AreEqual(today, DateOnly.FromDateTime(model.Open));
        Assert.IsFalse(await model.SaveAsync());
        Assert.IsNull(accounts.Saved);

        accounts.PendingList = null;
        pending.SetResult(await accounts.ListAsync());
        await load;

        Assert.IsTrue(model.Idle);
        Assert.AreEqual(2, model.Records.Count);
        model.Name = "New account";
        Assert.IsTrue(await model.SaveAsync());
        Assert.AreEqual(today, accounts.Saved?.OpenDate);
        Assert.AreEqual(accounts.Saved?.AccountId, model.Selected?.AccountId);
    }

    [TestMethod]
    public async Task AccountCreationSearchClosedNavigationAndRefreshKeepStableIds()
    {
        var (sessions, session) = await OpenAsync();
        var accounts = new Accounts();
        var register = new Register();
        var setup = new AccountSetupViewModel { Accounts = accounts, Session = session };
        await setup.LoadAsync();
        setup.Name = "New bank";
        setup.Type = AccountCatalog.Types[0];
        setup.GroupIndex = 5;
        Assert.IsTrue(await setup.SaveAsync());
        Assert.AreEqual((byte)5, accounts.Saved!.GroupId);
        using var model = new MainWindowViewModel { Accounts = accounts, Register = register, Session = session, Sessions = sessions };
        await model.RefreshAsync();
        await model.SelectAccountAsync(1);
        model.Selected = model.Rows.Single();
        Assert.AreEqual(2, model.Details.Count);
        Assert.AreEqual(25m, model.Rows.Single().Payment);
        model.Search = "counter";
        await model.ReadAsync();
        Assert.AreEqual(975m, model.Rows.Single().Balance);
        await model.SelectAccountAsync(2, 10);
        Assert.AreEqual("OTHER", model.GroupTitle);
        Assert.AreEqual(10L, model.Selected!.EntryId);
        Assert.AreEqual("", model.Search);
        await model.RefreshAsync();
        Assert.AreEqual(2L, model.AccountId);
        Assert.AreEqual(10L, model.Selected!.EntryId);
        Assert.AreEqual(2, model.Tree.Count);
        Assert.AreEqual(1, model.Tree[0].Children.Count);
        Assert.IsTrue(model.Tree[0].Children[0].Label.Contains("closed", StringComparison.Ordinal));
    }
    [TestMethod]
    public async Task ObsoleteSearchAndOldSessionCannotPublishDelayedResults()
    {
        var (sessions, session) = await OpenAsync();
        var register = new Register();
        using var model = new MainWindowViewModel { Accounts = new Accounts(), Register = register, Session = session, Sessions = sessions };
        await model.RefreshAsync();
        register.Pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var old = model.ReadAsync();
        register.Pending = null;
        model.Search = "new";
        await model.ReadAsync();
        Assert.AreEqual(975m, model.Balance);
        register.Delayed!.SetResult(new(1, []));
        await old;
        Assert.AreEqual(975m, model.Balance);
        Assert.AreEqual(1, model.Rows.Count);
        register.Pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var disconnected = model.ReadAsync();
        await sessions.DisconnectAsync(() => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        register.Delayed!.SetResult(new(999, []));
        await disconnected;
        Assert.AreEqual(975m, model.Balance);
    }
    [TestMethod]
    public async Task DetailNavigationIgnoresTransientGridDeselectionWhenRestoringEntry()
    {
        var (sessions, session) = await OpenAsync();
        using var ownedSession = session;
        using var model = new MainWindowViewModel { Accounts = new Accounts(), Register = new Register(), Session = session, Sessions = sessions };
        await model.RefreshAsync();
        model.SelectRegisterRow(model.Rows.Single());
        model.Search = "counter";
        model.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.Selected) && model.Selected is not null)
                model.SelectRegisterRow(null);
        };

        await model.SelectAccountAsync(2, 10);

        Assert.AreEqual(2L, model.AccountId);
        Assert.AreEqual(10L, model.Selected?.EntryId);
        Assert.AreEqual(2, model.Details.Count);
        model.SelectRegisterRow(null);
        Assert.IsNull(model.Selected);
    }

    [TestMethod]
    public async Task RefreshIgnoresGroupSelectionWhileReplacingTheAccountTree()
    {
        var (sessions, session) = await OpenAsync();
        using var ownedSession = session;
        var accounts = new Accounts();
        using var model = new MainWindowViewModel { Accounts = accounts, Register = new Register(), Session = session, Sessions = sessions };
        await model.RefreshAsync();
        await model.SelectAccountAsync(2, 10);
        accounts.Rename(2, "Renamed counter");

        Task? transientSelection = null;
        model.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.VisibleTree) &&
                model.VisibleTree.OfType<AccountGroup>().SingleOrDefault() is { } section)
            {
                transientSelection = model.SelectTreeItemAsync(section);
            }
        };

        await model.RefreshAsync();
        Assert.IsNotNull(transientSelection);
        await transientSelection;
        Assert.AreEqual("Renamed counter", model.AccountTitle);
        Assert.AreEqual(2L, model.AccountId);
        Assert.AreEqual(10L, model.Selected?.EntryId);

        // Selecting the group after the update still clears the register.
        await model.SelectTreeItemAsync(model.VisibleTree.OfType<AccountGroup>().Single());
        Assert.IsNull(model.AccountId);
    }

    [TestMethod]
    public async Task RefreshFollowsSelectedAccountToItsNewTabAndRestoresEntry()
    {
        var (sessions, session) = await OpenAsync();
        using var ownedSession = session;
        var accounts = new Accounts();
        using var model = new MainWindowViewModel
        {
            Accounts = accounts,
            Register = new Register(),
            Session = session,
            Sessions = sessions
        };

        await model.RefreshAsync();
        Assert.AreEqual("BANKS", model.GroupTitle);
        var accountId = model.AccountId;
        model.Search = "counter";
        model.Selected = model.Rows.Single();
        var entryId = model.Selected.EntryId;

        accounts.ChangeGroup(accountId!.Value, 2);
        await model.RefreshAsync();

        Assert.AreEqual("CREDIT CARDS", model.GroupTitle);
        Assert.AreEqual(accountId, model.AccountId);
        Assert.IsTrue(model.Tree.Single().IsSelected);
        Assert.AreEqual(entryId, model.Selected?.EntryId);
        Assert.AreEqual("counter", model.Search);
    }

    [TestMethod]
    public async Task OverlappingRefreshesRestoreEntryOnlyForTheCurrentAccountAndBook()
    {
        var (sessions, session) = await OpenAsync();
        var register = new Register();
        using var model = new MainWindowViewModel { Accounts = new Accounts(), Register = register, Session = session, Sessions = sessions };
        await model.RefreshAsync();
        var original = new RegisterResult(975, model.Rows.ToArray());
        model.Selected = original.Rows.Single();

        var firstRead = new TaskCompletionSource<RegisterResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        register.Pending = firstRead;
        var firstRefresh = model.RefreshAsync();
        Assert.AreSame(firstRead, register.Delayed);

        var secondRead = new TaskCompletionSource<RegisterResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        register.Pending = secondRead;
        var secondRefresh = model.RefreshAsync();
        Assert.AreSame(secondRead, register.Delayed);
        secondRead.SetResult(original);
        await secondRefresh;
        firstRead.SetResult(new(0, []));
        await firstRefresh;
        Assert.AreEqual(1L, model.AccountId);
        Assert.AreEqual(10L, model.Selected?.EntryId);

        var oldAccountRead = new TaskCompletionSource<RegisterResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        register.Pending = oldAccountRead;
        var oldAccountRefresh = model.RefreshAsync();
        register.Pending = null;
        await model.SelectAccountAsync(2);
        oldAccountRead.SetResult(original);
        await oldAccountRefresh;
        Assert.AreEqual(2L, model.AccountId);
        Assert.IsNull(model.Selected);

        model.Selected = model.Rows.Single();
        var oldBookRead = new TaskCompletionSource<RegisterResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        register.Pending = oldBookRead;
        var oldBookRefresh = model.RefreshAsync();
        await sessions.DisconnectAsync(() => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        oldBookRead.SetResult(original);
        await oldBookRefresh;
        Assert.IsNull(model.Selected);
    }

    [TestMethod]
    [DoNotParallelize]
    public async Task RegisterFailureTracesOnlyTheOperationAndSafeCategory()
    {
        var (sessions, session) = await OpenAsync();
        using var ownedSession = session;
        var register = new Register();
        using var model = new MainWindowViewModel { Accounts = new Accounts(), Register = register, Session = session, Sessions = sessions };
        await model.RefreshAsync();

        using var output = new StringWriter();
        using var listener = new System.Diagnostics.TextWriterTraceListener(output);
        System.Diagnostics.Trace.Listeners.Add(listener);
        try
        {
            register.Fail = true;
            model.Search = "synthetic private search";
            listener.Flush();
            var trace = output.ToString();
            StringAssert.Contains(trace, "operation=RegisterSearch category=InvalidOperation");
            Assert.IsFalse(trace.Contains("Synthetic read failure", StringComparison.Ordinal));
            Assert.IsFalse(trace.Contains("synthetic private search", StringComparison.Ordinal));
        }
        finally { System.Diagnostics.Trace.Listeners.Remove(listener); }
    }

    [TestMethod]
    public async Task EmptyBookCanRefreshAndSearchRepeatedly()
    {
        var (sessions, session) = await OpenAsync();
        var accounts = new Accounts();
        accounts.Clear();
        using var model = new MainWindowViewModel { Accounts = accounts, Register = new Register(), Session = session, Sessions = sessions };
        await model.RefreshAsync();
        await model.ReadAsync();
        model.Search = "empty";
        await model.ReadAsync();
        await model.RefreshAsync();
        Assert.AreEqual(0, model.Rows.Count);
        Assert.AreEqual(0m, model.Balance);
        Assert.IsNull(model.AccountId);
    }
    [TestMethod]
    public async Task AccountBrowserSortsFiltersHierarchyAndPreservesDraftAcrossViews()
    {
        var (_, session) = await OpenAsync();
        var accounts = new Accounts();
        await accounts.SaveAsync(new(null, null, "alpha", 1, null, new(2020, 1, 1), null));
        await accounts.SaveAsync(new(null, null, "A card", 3, null, new(2020, 1, 1), null));
        var model = new AccountSetupViewModel { Accounts = accounts, Session = session };
        await model.LoadAsync();
        CollectionAssert.AreEqual(new[] { "A card", "alpha", "Bank", "Closed counter" }, model.VisibleAccounts.Select(x => x.Account.Name).ToArray());
        Assert.IsTrue(model.IsTreeView);
        CollectionAssert.AreEqual(
            new[] { "(No parent)", "A card", "alpha", "Bank", "Bank:Closed counter" },
            model.Parents.Select(x => x.Name).ToArray());
        CollectionAssert.AreEqual(
            new[] { "Bank", "Cash", "Credit Card", "Investment/Brokerage", "Loan Payable", "Loan Receivable",
                "Other Asset", "Other Liability", "Equity", "Income", "Expense" },
            model.Types.Select(x => x.Name).ToArray());
        CollectionAssert.AreEqual(
            new[] { "alpha", "Bank", "A card" },
            model.AccountTree.Select(x => x.Account.Name).ToArray());
        Assert.AreEqual("Equity", model.AccountTree[1].Children.Single().TypeName);
        model.Search = "  EQUITY  ";
        Assert.AreEqual(1, model.VisibleAccounts.Count);
        Assert.AreEqual(2L, model.VisibleAccounts[0].Account.AccountId);
        Assert.AreEqual("Bank", model.AccountTree.Single().Account.Name);
        model.SelectedBrowserItem = model.VisibleAccounts.Single();
        model.Name = "Unsaved rename";
        var staleTreeItem = model.AccountTree.Single();
        model.IsAlphabeticalView = true;
        model.Search = "A card";
        model.SelectBrowserItem(staleTreeItem);
        Assert.IsNull(model.SelectedBrowserItem);
        Assert.AreEqual(2L, model.Selected!.AccountId);
        Assert.AreEqual("Unsaved rename", model.Name);
        model.Search = "EQUITY";
        model.IsTreeView = true;
        Assert.IsFalse(model.IsAlphabeticalView);
        Assert.IsTrue(model.AccountTree.Single().Children.Single().IsSelected);
        model.Search = "nothing matches";
        Assert.AreEqual(0, model.VisibleAccounts.Count);
        Assert.AreEqual(0, model.AccountTree.Count);
        Assert.AreEqual(2L, model.Selected!.AccountId);
        Assert.AreEqual("Unsaved rename", model.Name);
        model.SelectedBrowserItem = null; // WPF clears the list selection when filtering hides an item.
        model.IsAlphabeticalView = true;
        model.Search = "bank:closed";
        Assert.IsFalse(model.IsTreeView);
        Assert.AreEqual(2L, model.SelectedBrowserItem!.Account.AccountId);
        Assert.AreEqual("Unsaved rename", model.Name);
        model.Search = "";
        Assert.AreEqual(4, model.VisibleAccounts.Count);
        session.Dispose();
    }
    [TestMethod]
    public async Task SidebarRoutesLoanAndExpenseAccountsAndKeepsClosedDescendantBalances()
    {
        var (sessions, session) = await OpenAsync();
        var accounts = new Accounts();
        await accounts.SaveAsync(new(null, null, "Mortgage", 5, 5, new(2020, 1, 1), null));
        await accounts.SaveAsync(new(null, null, "Groceries", 11, 4, new(2020, 1, 1), null));
        await accounts.SaveAsync(new(null, null, "Salary", 10, 5, new(2020, 1, 1), null));
        await accounts.SaveAsync(new(null, null, "Loan with Banks override", 5, 1, new(2020, 1, 1), null));
        using var model = new MainWindowViewModel { Accounts = accounts, Register = new Register(), Session = session, Sessions = sessions };
        await model.RefreshAsync();

        Assert.AreEqual("BANKS", model.GroupTitle);
        Assert.AreEqual($"{975m:N2}", model.Tree[0].BalanceLabel);
        CollectionAssert.AreEqual(new[] { "Bank", "Loan with Banks override" }, model.Tree.Select(node => node.Label).ToArray());

        await model.SelectAccountAsync(3, 10);
        Assert.AreEqual("LOANS PAYABLE", model.GroupTitle);
        Assert.AreEqual("Mortgage", model.Tree.Single().Label);
        Assert.AreEqual(10L, model.Selected!.EntryId);

        await model.SelectAccountAsync(2, 10);
        Assert.AreEqual("OTHER", model.GroupTitle);
        var sections = model.VisibleTree.Cast<AccountGroup>().ToArray();
        CollectionAssert.AreEqual(new[] { "Equity", "Income", "Expenses" }, sections.Select(section => section.Name).ToArray());
        var closed = sections[0].Children.Single().Children.Single();
        Assert.AreEqual("Closed counter (closed)", closed.Label);
        Assert.IsTrue(closed.IsSelected);
        Assert.AreEqual("Bank:Closed counter", model.AccountPath);

        await model.ClearAccountSelectionAsync();
        Assert.IsNull(model.AccountId);
        Assert.AreEqual("—", model.BalanceLabel);
        Assert.AreEqual("Select an account", model.EmptyTitle);
        model.GroupIndex = 0;
        Assert.AreEqual(1L, model.AccountId);
        session.Dispose();
    }
    [TestMethod]
    public async Task RegisterEmptyStateDistinguishesLoadingNoMatchesAndReadFailure()
    {
        var (sessions, session) = await OpenAsync();
        var register = new Register();
        using var model = new MainWindowViewModel { Accounts = new Accounts(), Register = register, Session = session, Sessions = sessions };
        await model.RefreshAsync();
        register.Pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var loading = model.ReadAsync();
        Assert.AreEqual(RegisterReadState.Loading, model.ReadState);
        Assert.AreEqual("Loading transactions…", model.EmptyTitle);
        register.Pending.SetResult(new(975, []));
        await loading;
        register.Pending = null;
        Assert.AreEqual(RegisterReadState.Loaded, model.ReadState);
        Assert.AreEqual("No transactions to show", model.EmptyTitle);
        Assert.IsTrue(model.EmptyDescription.Contains("No matching transactions from", StringComparison.Ordinal));
        register.Fail = true;
        await model.ReadAsync();
        Assert.AreEqual(RegisterReadState.Failed, model.ReadState);
        Assert.AreEqual("Unable to load transactions", model.EmptyTitle);
        register.Fail = false;
        register.ProcedureMismatch = true;
        await model.ReadAsync();
        StringAssert.Contains(model.EmptyDescription, "ReadAccountRegister");
        session.Dispose();
    }
    internal static async Task<(BookSessionCoordinator, BookSession)> OpenAsync()
    {
        var coordinator = new BookSessionCoordinator { Connections = new Connections(), Profiles = new Store() };
        var result = await coordinator.SwitchAsync(new(Guid.NewGuid(), "Synthetic", new()
        {
            ConnectionString = "unused"
        }), () => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        return (coordinator, result.Value!);
    }
    internal sealed class Accounts : IAccountService
    {
        public AccountRecord? Saved;
        public void Clear() => records.Clear();
        private readonly List<AccountRecord> records = [new(1, 1, null, "Bank", 1, 1, new(2020, 1, 1), null), new(2, 1, 1, "Closed counter", 9, 5, new(2020, 1, 1), new(2026, 1, 1))];
        public void Rename(long accountId, string name)
        {
            var index = records.FindIndex(account => account.AccountId == accountId);
            records[index] = records[index] with
            {
                Name = name
            };
        }
        public void ChangeGroup(long accountId, byte groupId)
        {
            var index = records.FindIndex(account => account.AccountId == accountId);
            records[index] = records[index] with
            {
                GroupId = groupId
            };
        }
        public Task<IReadOnlyList<AccountRecord>>? PendingList
        {
            get; set;
        }
        public CancellationToken ListToken
        {
            get; private set;
        }
        public bool IgnoreCancellation
        {
            get; init;
        }
        public Task<OperationResult<AccountRecord>>? PendingSave
        {
            get; set;
        }
        public Task<IReadOnlyList<AccountRecord>> ListAsync(CancellationToken ct = default)
        {
            ListToken = ct;
            if (PendingList is null)
                return Task.FromResult<IReadOnlyList<AccountRecord>>(records.ToArray());
            return IgnoreCancellation ? PendingList : PendingList.WaitAsync(ct);
        }
        public Task<OperationResult<AccountRecord>> SaveAsync(AccountRequest r, CancellationToken ct = default)
        {
            if (PendingSave is not null)
                return PendingSave;
            Saved = new(records.Count + 1, 1, r.ParentAccountId, r.Name, r.TypeId, r.GroupId ?? 1, r.OpenDate, r.CloseDate);
            records.Add(Saved);
            return Task.FromResult(OperationResult<AccountRecord>.Success(Saved));
        }
    }
    private sealed class Register : IRegisterService
    {
        public TaskCompletionSource<RegisterResult>? Pending, Delayed;
        public RegisterResult? Result
        {
            get; init;
        }
        public bool Fail;
        public bool ProcedureMismatch;
        public Task<RegisterResult> ReadAsync(long id, DateOnly today, string search, CancellationToken ct = default)
        {
            if (ProcedureMismatch)
                throw new InvalidDataException("Deploy the current ReadAccountRegister procedure.");
            if (Fail)
                throw new InvalidOperationException("Synthetic read failure");
            if (Pending is { } pending)
            {
                Delayed = pending;
                return pending.Task;
            }
            return Task.FromResult(Result ?? new RegisterResult(975, [new(10, new(2026, 11, 17), "Synthetic", "Counter", 25, null, 975, "Uncleared")]));
        }
        public Task<IReadOnlyList<EntryLine>>? DetailResult
        {
            get; set;
        }
        public int DetailReads
        {
            get; private set;
        }
        public Task<IReadOnlyList<EntryLine>> DetailsAsync(long entry, CancellationToken ct = default)
        {
            DetailReads++;
            return DetailResult ?? Task.FromResult<IReadOnlyList<EntryLine>>([new(1, 1, "Bank", 0, 25, 0, null, null), new(2, 2, "Closed counter", 25, 0, 0, null, null)]);
        }
        public Task<IReadOnlyDictionary<long, decimal>> BalancesAsync(DateOnly today, CancellationToken ct = default) => Task.FromResult<IReadOnlyDictionary<long, decimal>>(new Dictionary<long, decimal> { { 1, 975 }, { 2, 25 } });
    }
    private sealed class Connections : IBookConnectionService
    {
        public Task<OperationResult<BookInfo>> TestAsync(ConnectionSettings settings, CancellationToken ct = default) => Task.FromResult(OperationResult<BookInfo>.Success(new(Guid.NewGuid(), "Synthetic", "USD", "UTC")));
        public Task<OperationResult<BookInfo>> OpenAsync(ConnectionProfile profile, CancellationToken ct = default) => TestAsync(profile.Settings, ct);
    }
    private sealed class Store : IProfileStore
    {
        public Task<OperationResult<ProfileConfiguration>> LoadAsync(CancellationToken ct = default) => Task.FromResult(OperationResult<ProfileConfiguration>.Success(ProfileConfiguration.Empty));
        public Task<OperationResult<bool>> SaveAsync(ProfileConfiguration value, CancellationToken ct = default) => Task.FromResult(OperationResult<bool>.Success(true));
    }
}
