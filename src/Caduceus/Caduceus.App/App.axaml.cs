using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Caduceus.App.Services;
using Caduceus.App.Views;
using Faruq.ViewModels.Panels;
using Faruq.ViewModels.Transfer;
using Faruq.ViewModels.FileSystem;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Caduceus.App;

public partial class App : Application
{
    private IServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var sp = AppBuilderExtensions.GetServiceProvider();
        if (sp is not null)
        {
            _serviceProvider = sp;
            var dualPanel = sp.GetRequiredService<DualPanelViewModel>();
            var connection = sp.GetRequiredService<AbdulConnection>();
            var transferManager = sp.GetRequiredService<TransferManagerViewModel>();

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new MainWindow(dualPanel, connection, transferManager);
            }
        }
        else
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                var dualPanel = new DualPanelViewModel();
                var connection = new AbdulConnection();
                var transferManager = new TransferManagerViewModel();
                desktop.MainWindow = new MainWindow(dualPanel, connection, transferManager);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}