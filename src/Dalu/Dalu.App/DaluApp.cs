using Dalu.App.KeyBindings;
using Dalu.App.Views;
using Faruq.Core.Models;
using Faruq.ViewModels.Connection;
using Faruq.ViewModels.FileSystem;
using Faruq.ViewModels.Panels;
using Faruq.ViewModels.Transfer;
using Microsoft.AspNetCore.SignalR.Client;
using Spectre.Console;

namespace Dalu.App;

public class DaluApp
{
    private readonly AbdulClient _client;
    private readonly ConnectionViewModel _connection;
    private readonly DualPanelViewModel _dualPanel;
    private readonly TransferManagerViewModel _transferManager;
    private int _selectedIndex;
    private bool _running;

    public DaluApp(AbdulClient client, ConnectionViewModel connection, DualPanelViewModel dualPanel, TransferManagerViewModel transferManager)
    {
        _client = client;
        _connection = connection;
        _dualPanel = dualPanel;
        _transferManager = transferManager;

        _client.ConnectionStateChanged += state =>
        {
            _connection.ConnectionStatus = state switch
            {
                HubConnectionState.Connected => ConnectionStatus.Connected,
                HubConnectionState.Connecting => ConnectionStatus.Connecting,
                HubConnectionState.Reconnecting => ConnectionStatus.Reconnecting,
                _ => ConnectionStatus.Disconnected,
            };
        };
    }

    public async Task RunAsync()
    {
        _running = true;

        await ListDirectoryForPanel(_dualPanel.LeftPanel, "/");
        await ListDirectoryForPanel(_dualPanel.RightPanel, "/");

        while (_running)
        {
            Render();
            if (!Console.KeyAvailable)
            {
                await Task.Delay(50);
                continue;
            }

            var key = Console.ReadKey(true);
            HandleKey(key.Key, key.Modifiers);
        }
    }

    private async Task ListDirectoryForPanel(PanelViewModel panel, string path)
    {
        panel.IsLoading = true;
        panel.ErrorMessage = null;

        try
        {
            var entries = await _client.ListDirectoryAsync(path);
            panel.NavigateTo(path);

            var viewModels = entries
                .OrderByDescending(e => e.IsDirectory)
                .ThenBy(e => e.Name)
                .Select(e => new FileEntryViewModel(e))
                .ToList();

            panel.SetFiles(viewModels);
        }
        catch (Exception ex)
        {
            panel.ErrorMessage = ex.Message;
        }
        finally
        {
            panel.IsLoading = false;
        }
    }

    private void Render()
    {
        AnsiConsole.Clear();
        var panelHeight = Math.Max(10, Console.WindowHeight / 2 - 4);
        AnsiConsole.Write(MainView.Render(_connection, _dualPanel, _transferManager, panelHeight));
    }

    private void HandleKey(ConsoleKey key, ConsoleModifiers modifiers)
    {
        var action = McKeyBindings.Resolve(key, modifiers);

        switch (action)
        {
            case KeyAction.Quit:
                _running = false;
                break;
            case KeyAction.SwitchPanel:
                _dualPanel.ToggleActiveCommand.Execute(null);
                break;
            case KeyAction.Open:
                OpenSelected().GetAwaiter().GetResult();
                break;
            case KeyAction.NavigateUp:
                NavigateUp().GetAwaiter().GetResult();
                break;
            case KeyAction.Select:
                ToggleSelection();
                break;
            case KeyAction.SelectAll:
                ActivePanel.SelectAllCommand.Execute(null);
                break;
            case KeyAction.Copy:
                _dualPanel.CopyActiveToInactiveCommand.Execute(null);
                break;
            case KeyAction.Move:
                _dualPanel.MoveActiveToInactiveCommand.Execute(null);
                break;
            case KeyAction.Mkdir:
                PromptMkdir();
                break;
            case KeyAction.Delete:
                ActivePanel.DeleteSelectedCommand.Execute(null);
                break;
            case KeyAction.Cancel:
                break;
            case KeyAction.View:
            case KeyAction.Edit:
            case KeyAction.Properties:
            default:
                break;
        }

        UpdateSelection();
    }

    private PanelViewModel ActivePanel => _dualPanel.Active;

    private async Task OpenSelected()
    {
        var selected = ActivePanel.Files.ElementAtOrDefault(_selectedIndex);
        if (selected is null) return;

        if (selected.IsDirectory)
        {
            _selectedIndex = 0;
            await ListDirectoryForPanel(ActivePanel, selected.Path);
        }
    }

    private async Task NavigateUp()
    {
        var current = ActivePanel.CurrentPath;
        if (string.IsNullOrEmpty(current) || current == "/") return;

        var parent = current.EndsWith('/')
            ? current.TrimEnd('/').LastIndexOf('/') is int idx and >= 0
                ? current[..idx] + "/"
                : "/"
            : System.IO.Path.GetDirectoryName(current);

        if (string.IsNullOrEmpty(parent)) parent = "/";

        _selectedIndex = 0;
        await ListDirectoryForPanel(ActivePanel, parent);
    }

    private void ToggleSelection()
    {
        var file = ActivePanel.Files.ElementAtOrDefault(_selectedIndex);
        if (file is null) return;

        file.IsSelected = !file.IsSelected;
        if (file.IsSelected)
            ActivePanel.SelectedFiles.Add(file);
        else
            ActivePanel.SelectedFiles.Remove(file);

        if (_selectedIndex < ActivePanel.Files.Count - 1)
            _selectedIndex++;
    }

    private void UpdateSelection()
    {
        for (var i = 0; i < ActivePanel.Files.Count; i++)
        {
            ActivePanel.Files[i].IsSelected = i == _selectedIndex;
        }
    }

    private void PromptMkdir()
    {
        var name = AnsiConsole.Ask<string>("Directory name:");
        if (!string.IsNullOrWhiteSpace(name))
        {
            var fullPath = ActivePanel.CurrentPath.TrimEnd('/') + "/" + name;
            _client.CreateDirectoryAsync(fullPath).GetAwaiter().GetResult();
            _ = ListDirectoryForPanel(ActivePanel, ActivePanel.CurrentPath);
        }
    }
}