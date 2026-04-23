using Dalu.App;
using Dalu.App.Views;
using Faruq.Core.Localization;
using Faruq.Core.Protocol;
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

var username = config["Abdul:Dalu:Username"] ?? "dalu-user";
var locale = config["Abdul:Dalu:Locale"] ?? "en";

var localeManager = new LocaleManager(
    Path.Combine(AppContext.BaseDirectory, "locales"),
    locale);

var connection = new ConnectionViewModel { HubUrl = hubUrl };
var loginVm = new LoginViewModel { HubUrl = hubUrl };
var hubSelector = new HubSelectorViewModel();
var dualPanel = new DualPanelViewModel();
var transferManager = new TransferManagerViewModel();

var client = new AbdulClient(hubUrl);

ConnectResponse? session = null;

try
{
    AnsiConsole.Status()
        .Start("Connecting to hub...", async ctx =>
        {
            try
            {
                session = await client.ConnectAsync(username);
                connection.ConnectionStatus = ConnectionStatus.Connected;
                connection.SessionId = session.SessionId;
                connection.ConnectedAt = DateTimeOffset.UtcNow;
                connection.TransportMode = session.AssignedMode.ToString();
            }
            catch (Exception)
            {
                connection.ConnectionStatus = ConnectionStatus.Failed;
            }
        });
}
catch (Exception)
{
    connection.ConnectionStatus = ConnectionStatus.Failed;
}

while (!client.IsConnected)
{
    var (inputUser, inputPass, resolvedUrl) = LoginView.Show(loginVm, hubSelector, hubUrl);
    username = inputUser;
    loginVm.Username = inputUser;
    loginVm.Password = inputPass;
    loginVm.HubUrl = resolvedUrl;
    connection.HubUrl = resolvedUrl;

    client = new AbdulClient(resolvedUrl);

    try
    {
        AnsiConsole.Status()
            .Start("Authenticating...", async ctx =>
            {
                try
                {
                    session = await client.ConnectAsync(username);
                    connection.ConnectionStatus = ConnectionStatus.Connected;
                    connection.SessionId = session.SessionId;
                    connection.ConnectedAt = DateTimeOffset.UtcNow;
                    connection.TransportMode = session.AssignedMode.ToString();
                }
                catch (Exception)
                {
                    connection.ConnectionStatus = ConnectionStatus.Failed;
                }
            });
    }
    catch (Exception)
    {
        connection.ConnectionStatus = ConnectionStatus.Failed;
    }

    if (client.IsConnected) break;

    AnsiConsole.MarkupLine("[red]Connection failed. Press any key to retry or Esc to quit.[/]");
    var retryKey = Console.ReadKey(true);
    if (retryKey.Key == ConsoleKey.Escape)
        return;
}

var app = new DaluApp(client, connection, dualPanel, transferManager);
await app.RunAsync();
await client.DisconnectAsync();