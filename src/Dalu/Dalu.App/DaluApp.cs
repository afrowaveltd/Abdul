using Dalu.App.KeyBindings;
using Dalu.App.Views;
using Faruq.ViewModels.Connection;
using Faruq.ViewModels.Panels;
using Faruq.ViewModels.Transfer;
using Spectre.Console;

namespace Dalu.App;

public class DaluApp
{
    private readonly ConnectionViewModel _connection;
    private readonly DualPanelViewModel _dualPanel;
    private readonly TransferManagerViewModel _transferManager;
    private int _selectedIndex;
    private bool _running;

    public DaluApp(ConnectionViewModel connection, DualPanelViewModel dualPanel, TransferManagerViewModel transferManager)
    {
        _connection = connection;
        _dualPanel = dualPanel;
        _transferManager = transferManager;
    }

    public void Run()
    {
        _running = true;
        _dualPanel.LeftPanel.NavigateTo(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        _dualPanel.RightPanel.NavigateTo(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

        while (_running)
        {
            Render();
            var key = Console.ReadKey(true);
            HandleKey(key.Key, key.Modifiers);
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
                OpenSelected();
                break;
            case KeyAction.NavigateUp:
                ActivePanel.NavigateUpCommand.Execute(null);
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

    private void OpenSelected()
    {
        var selected = ActivePanel.Files.ElementAtOrDefault(_selectedIndex);
        if (selected is null) return;

        if (selected.IsDirectory)
        {
            ActivePanel.NavigateTo(selected.Path);
            _selectedIndex = 0;
        }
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
            ActivePanel.CreateFolderCommand.Execute(null);
        }
    }
}