using Avalonia;
using System;
using Caduceus.App.Services;
using Faruq.ViewModels.Panels;
using Faruq.ViewModels.Transfer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Caduceus.App;

class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddSingleton<AbdulConnection>();
        services.AddSingleton<DualPanelViewModel>();
        services.AddSingleton<TransferManagerViewModel>();

        var sp = services.BuildServiceProvider();

        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace()
            .With(sp);
    }
}

static class AppBuilderExtensions
{
    private static ServiceProvider? _sp;

    public static AppBuilder With(this AppBuilder builder, ServiceProvider sp)
    {
        _sp = sp;
        return builder;
    }

    public static ServiceProvider? GetServiceProvider() => _sp;
}