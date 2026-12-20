using Autofac;
using FatStacks.Core.Connections;
using FatStacks.Core.Contracts;
using FatStacks.Desktop.ViewModels;
using FatStacks.Infrastructure.Configuration;
using FatStacks.Infrastructure.Connections;

namespace FatStacks.Desktop.Composition;

public sealed class ConnectionModule(string profilePath) : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<WindowsSecretProtector>().As<ISecretProtector>().SingleInstance();
        builder.RegisterType<ProfileStore>().WithParameter("path", profilePath)
            .As<IProfileStore>().PropertiesAutowired().SingleInstance();
        builder.RegisterType<SqlTransport>().SingleInstance();
        builder.RegisterType<ConnectionService>().As<IBookConnectionService>().PropertiesAutowired().SingleInstance();
        builder.RegisterType<DatabaseSetup>().As<IDatabaseSetup>().PropertiesAutowired().SingleInstance();
        builder.RegisterType<BookSessionCoordinator>().PropertiesAutowired().SingleInstance();
        builder.RegisterType<ConnectionViewModel>().PropertiesAutowired().SingleInstance();
        builder.RegisterType<StartupViewModel>().PropertiesAutowired().SingleInstance();
    }
}
