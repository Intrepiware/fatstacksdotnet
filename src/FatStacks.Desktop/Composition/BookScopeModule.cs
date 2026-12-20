using Autofac;
using FatStacks.Core.Reconciliation;
using FatStacks.Infrastructure.Reconciliation;
using FatStacks.Core.Accounts;
using FatStacks.Core.Calendar;
using FatStacks.Core.Journal;
using FatStacks.Core.Connections;
using FatStacks.Core.Register;
using FatStacks.Desktop.ViewModels;
using FatStacks.Infrastructure.Accounts;
using FatStacks.Infrastructure.Persistence;
using FatStacks.Infrastructure.Register;
namespace FatStacks.Desktop.Composition;

// Keep active-book registrations together so their ownership can be tested without WPF.
public sealed class BookScopeModule(BookSession session) : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        // BookSessionCoordinator cancels and disposes this instance after writes finish.
        builder.RegisterInstance(session).ExternallyOwned();
        builder.RegisterInstance(session.Profile.Settings);
        builder.Register(_ => new BookCalendar(session.Book.TimeZoneId));
        builder.RegisterType<JournalService>().As<IJournalService>().PropertiesAutowired();
        builder.RegisterType<JournalEditorViewModel>().PropertiesAutowired();
        builder.RegisterType<AccountService>().As<IAccountService>().PropertiesAutowired().InstancePerLifetimeScope();
        builder.RegisterType<ReconciliationService>().As<IReconciliationService>().PropertiesAutowired().InstancePerLifetimeScope();
        builder.RegisterType<RegisterService>().As<IRegisterService>().PropertiesAutowired();
        builder.RegisterType<MainWindowViewModel>().PropertiesAutowired();
        builder.RegisterType<AccountSetupViewModel>().PropertiesAutowired();
        builder.RegisterType<FatStacks.Infrastructure.Books.BookSettingsService>().PropertiesAutowired();
        builder.RegisterType<FatStacks.Infrastructure.Securities.SecurityService>().PropertiesAutowired();
        builder.RegisterType<FatStacks.Infrastructure.Securities.HoldingQuery>().PropertiesAutowired();
        builder.RegisterType<FatStacks.Core.Securities.HoldingService>().PropertiesAutowired();
        builder.RegisterType<BookSettingsViewModel>().PropertiesAutowired();
        builder.RegisterType<SecuritySetupViewModel>().PropertiesAutowired();
        builder.RegisterType<HoldingEntryViewModel>().PropertiesAutowired();
        builder.RegisterType<BookDatabase>().InstancePerLifetimeScope();
        builder.RegisterType<StoredProcedureRepository>().AsSelf().As<IJournalStore>().PropertiesAutowired().InstancePerLifetimeScope();
    }
}
