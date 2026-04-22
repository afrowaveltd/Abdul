using Faruq.ViewModels.Connection;
using Spectre.Console;

namespace Dalu.App.Views;

public static class LoginView
{
    public static (string Username, string Password, string HubUrl) Show(LoginViewModel loginVm, HubSelectorViewModel hubSelector, string? hubUrlArg = null)
    {
        AnsiConsole.Clear();
        AnsiConsole.Write(new FigletText("Abdul").Color(Color.Blue));
        AnsiConsole.WriteLine();

        var hubUrl = hubUrlArg
            ?? (hubSelector.AvailableHubs.Count > 0
                ? ShowHubSelection(hubSelector)
                : AnsiConsole.Ask<string>("Hub URL:"));

        var username = AnsiConsole.Ask<string>("Username:");
        var password = AnsiConsole.Prompt(
            new TextPrompt<string>("Password:")
                .Secret()
                .PromptStyle("red"));

        return (username, password, hubUrl);
    }

    private static string ShowHubSelection(HubSelectorViewModel hubSelector)
    {
        if (hubSelector.AvailableHubs.Count == 0)
            return AnsiConsole.Ask<string>("Hub URL:");

        var selection = AnsiConsole.Prompt(
            new SelectionPrompt<HubInfo>()
                .Title("Select a hub:")
                .UseConverter(h => $"{h.Name} ({h.Url})")
                .AddChoices(hubSelector.AvailableHubs));

        return selection.Url;
    }
}