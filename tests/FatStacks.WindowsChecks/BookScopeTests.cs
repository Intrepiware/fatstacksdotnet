using Autofac;
using FatStacks.Core.Accounts;
using FatStacks.Core.Register;
using FatStacks.Core.Connections;
using FatStacks.Desktop.Composition;
using FatStacks.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace FatStacks.WindowsChecks;

[TestClass]
public sealed class BookScopeTests
{
    [TestMethod]
    public async Task AccountServiceIsSharedOnlyWithinItsBookScope()
    {
        var (sessions, first) = await RegisterJourneyTests.OpenAsync();
        using var container = new ContainerBuilder().Build();
        using var firstScope = container.BeginLifetimeScope(b => b.RegisterModule(new BookScopeModule(first)));
        var accounts = firstScope.Resolve<IAccountService>();
        Assert.AreSame(accounts, firstScope.Resolve<IAccountService>());

        var result = await sessions.SwitchAsync(first.Profile with
        {
            ProfileId = Guid.NewGuid()
        },
            () => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        Assert.IsTrue(result.IsSuccess);
        using var second = result.Value!;
        using var secondScope = container.BeginLifetimeScope(b => b.RegisterModule(new BookScopeModule(second)));
        var nextAccounts = secondScope.Resolve<IAccountService>();
        Assert.AreSame(nextAccounts, secondScope.Resolve<IAccountService>());
        Assert.AreNotSame(accounts, nextAccounts);
    }

    [TestMethod]
    public async Task DetailReadsUseEachBooksAccountServiceAndCancelWithThatBook()
    {
        var (sessions, first) = await RegisterJourneyTests.OpenAsync();
        using var container = new ContainerBuilder().Build();
        var accounts = new RegisterJourneyTests.Accounts { PendingList = new TaskCompletionSource<IReadOnlyList<AccountRecord>>().Task };
        using var firstScope = container.BeginLifetimeScope(builder =>
        {
            builder.RegisterModule(new BookScopeModule(first));
            builder.RegisterInstance(accounts).As<IAccountService>();
        });
        var register = firstScope.Resolve<IRegisterService>();
        var pending = register.DetailsAsync(1, first.Reads.Token);
        Assert.AreEqual(first.Reads.Token, accounts.ListToken);
        var result = await sessions.SwitchAsync(first.Profile with
        {
            ProfileId = Guid.NewGuid()
        },
            () => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        Assert.IsTrue(result.IsSuccess);
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => pending.WaitAsync(TimeSpan.FromSeconds(5)));

        using var second = result.Value!;
        var nextAccounts = new RegisterJourneyTests.Accounts { PendingList = accounts.PendingList };
        using var secondScope = container.BeginLifetimeScope(builder =>
        {
            builder.RegisterModule(new BookScopeModule(second));
            builder.RegisterInstance(nextAccounts).As<IAccountService>();
        });
        var nextRead = secondScope.Resolve<IRegisterService>().DetailsAsync(1, second.Reads.Token);
        Assert.AreEqual(second.Reads.Token, nextAccounts.ListToken);
        Assert.IsFalse(nextRead.IsCompleted);
        await sessions.DisconnectAsync(() => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => nextRead.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [TestMethod]
    public async Task HoldingReadsCancelOnCloseAndNextScopeUsesNewBook()
    {
        var (sessions, first) = await RegisterJourneyTests.OpenAsync();
        var builder = new ContainerBuilder();
        using var container = builder.Build();
        var accounts = new RegisterJourneyTests.Accounts { PendingList = new TaskCompletionSource<IReadOnlyList<FatStacks.Core.Accounts.AccountRecord>>().Task };
        using (var scope = container.BeginLifetimeScope(b =>
        {
            b.RegisterModule(new BookScopeModule(first));
            b.RegisterInstance(accounts).As<FatStacks.Core.Accounts.IAccountService>();
        }))
        {
            var editor = scope.Resolve<HoldingEntryViewModel>();
            Assert.AreEqual(first.Reads.Token, scope.Resolve<BookSettingsViewModel>().SessionReads);
            Assert.AreEqual(first.Reads.Token, scope.Resolve<SecuritySetupViewModel>().SessionReads);
            using var dialog = CancellationTokenSource.CreateLinkedTokenSource(editor.SessionReads);
            var pending = editor.LoadAsync(dialog.Token);
            Assert.IsFalse(pending.IsCompleted);
            dialog.Cancel();
            await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => pending.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.IsEmpty(editor.Accounts);
        }
        var next = await sessions.SwitchAsync(first.Profile with
        {
            ProfileId = Guid.NewGuid()
        },
            () => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        Assert.IsTrue(next.IsSuccess);
        using var second = container.BeginLifetimeScope(b => b.RegisterModule(new BookScopeModule(next.Value!)));
        Assert.AreEqual(next.Value!.Reads.Token, second.Resolve<HoldingEntryViewModel>().SessionReads);
        Assert.AreEqual(next.Value.Reads.Token, second.Resolve<BookSettingsViewModel>().SessionReads);
        Assert.AreEqual(next.Value.Reads.Token, second.Resolve<SecuritySetupViewModel>().SessionReads);
    }

    [TestMethod]
    public async Task ClosingResolvedBookScopeLeavesSessionDisposalWithCoordinator()
    {
        var (sessions, session) = await RegisterJourneyTests.OpenAsync();
        var reads = session.Reads.Token;
        var builder = new ContainerBuilder();
        builder.RegisterInstance(sessions);
        using var container = builder.Build();
        using var scope = container.BeginLifetimeScope(b => b.RegisterModule(new BookScopeModule(session)));
        var model = scope.Resolve<MainWindowViewModel>();
        scope.Resolve<AccountSetupViewModel>();
        sessions.SessionChanged += (_, _) => { if (sessions.Active is null) scope.Dispose(); };

        var result = await sessions.DisconnectAsync(() => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));

        Assert.IsTrue(result.IsSuccess);
        Assert.IsNull(sessions.Active);
        Assert.IsTrue(reads.IsCancellationRequested);
        Assert.IsFalse(model.IsCurrent);
        model.Dispose(); // MainWindow also releases its reference after scope cleanup.
    }

    [TestMethod]
    public async Task DisposingScopeDoesNotDisposeCoordinatorOwnedSession()
    {
        var (sessions, session) = await RegisterJourneyTests.OpenAsync();
        var reads = session.Reads.Token;
        var builder = new ContainerBuilder();
        builder.RegisterInstance(sessions);
        using var container = builder.Build();
        using (var scope = container.BeginLifetimeScope(b => b.RegisterModule(new BookScopeModule(session))))
            scope.Resolve<MainWindowViewModel>();

        Assert.IsFalse(reads.IsCancellationRequested);
        Assert.AreSame(session, sessions.Active);
        await sessions.DisconnectAsync(() => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        Assert.IsTrue(reads.IsCancellationRequested);
    }
}
