using System.IO;
using System.Windows;
using Autofac;
using FatStacks.Desktop.Composition;
using FatStacks.Core.Connections;
namespace FatStacks.Desktop;

public partial class App : Application
{
    private IContainer? container;
    private ILifetimeScope? bookScope;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        WindowShortcuts.Register();
        DispatcherUnhandledException += (_, args) =>
        {
            // Log only an error category, never exception text, values, or SQL details.
            var message = FatStacks.Infrastructure.Diagnostics.DatabaseErrors.ReportApplicationFailure(args.Exception);
            MessageBox.Show(message, "Fat Stacks.NET", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
            Shutdown(1);
        };
        var builder = new ContainerBuilder();
        var profilePath = Environment.GetEnvironmentVariable("FATSTACKS_PROFILE_PATH")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FatStacks", "profiles.json");
        builder.RegisterModule(new ConnectionModule(profilePath));
        builder.RegisterType<MainWindow>().PropertiesAutowired().SingleInstance();
        container = builder.Build();
        var sessions = container.Resolve<BookSessionCoordinator>();
        sessions.SessionChanged += (_, _) =>
        {
            bookScope?.Dispose();
            bookScope = null;
            if (sessions.Active is { } active)
                bookScope = container.BeginLifetimeScope(b => b.RegisterModule(new BookScopeModule(active)));
        };
        MainWindow = container.Resolve<MainWindow>();
        MainWindow.Show();
    }
    internal T? ResolveBook<T>() where T : class => bookScope?.Resolve<T>();
    protected override void OnExit(ExitEventArgs e)
    {
        bookScope?.Dispose();
        container?.Dispose();
        base.OnExit(e);
    }
}
