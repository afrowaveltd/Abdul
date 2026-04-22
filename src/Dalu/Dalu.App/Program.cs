using Dalu.App;
using Faruq.Core.Localization;
using Faruq.ViewModels.Connection;
using Faruq.ViewModels.Panels;
using Faruq.ViewModels.Transfer;
using Microsoft.Extensions.Configuration;
using Spectre.Console;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .Build();

var hubUrl = args.Length > 0
    ? args[0]
    : config["Abdul:Dalu:HubUrl"] ?? "https://localhost:5100/hubs/control";

var localeManager = new LocaleManager(
    Path.Combine(AppContext.BaseDirectory, "locales"),
    config["Abdul:Dalu:Locale"] ?? "en");

var connection = new ConnectionViewModel { HubUrl = hubUrl };
var loginVm = new LoginViewModel { HubUrl = hubUrl };
var hubSelector = new HubSelectorViewModel();
var dualPanel = new DualPanelViewModel();
var transferManager = new TransferManagerViewModel();

AnsiConsole.Status()
    .Start("Connecting to hub...", ctx =>
    {
        connection.ConnectCommand.Execute(null);
    });

if (connection.ConnectionStatus != ConnectionStatus.Connected)
{
    var (username, password, resolvedUrl) = Dalu.App.Views.LoginView.Show(loginVm, hubSelector, hubUrl);
    loginVm.Username = username;
    loginVm.Password = password;
    loginVm.HubUrl = resolvedUrl;
    connection.HubUrl = resolvedUrl;

    AnsiConsole.Status()
        .Start("Authenticating...", ctx =>
        {
            loginVm.LoginCommand.Execute(null);
            connection.ConnectCommand.Execute(null);
        });
}

var app = new DaluApp(connection, dualPanel, transferManager);
app.Run();