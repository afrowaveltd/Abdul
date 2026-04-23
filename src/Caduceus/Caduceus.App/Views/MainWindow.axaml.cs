using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Caduceus.App.Services;
using Faruq.Core.Models;
using Faruq.ViewModels.FileSystem;
using Faruq.ViewModels.Panels;
using Faruq.ViewModels.Transfer;

namespace Caduceus.App.Views;

public partial class MainWindow : Window
{
    private DualPanelViewModel _viewModel = null!;
    private AbdulConnection _connection = null!;
    private TransferManagerViewModel _transferManager = null!;

    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(DualPanelViewModel viewModel, AbdulConnection connection, TransferManagerViewModel transferManager) : this()
    {
        _viewModel = viewModel;
        _connection = connection;
        _transferManager = transferManager;
        DataContext = viewModel;
        TransferList.ItemsSource = transferManager.ActiveTransfers;

        Loaded += OnLoaded;
        _connection.ConnectionStateChanged += OnConnectionStateChanged;

        _viewModel.LeftPanel.Files.CollectionChanged += (_, _) => UpdateLeftStatus();
        _viewModel.RightPanel.Files.CollectionChanged += (_, _) => UpdateRightStatus();
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(_viewModel.ActivePanel))
                UpdateActivePanelHighlight();
        };
    }

    private async void OnLoaded(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        UpdateActivePanelHighlight();

        if (!string.IsNullOrEmpty(_connection.HubUrl))
        {
            HubUrlBox.Text = _connection.HubUrl;
        }

        await LoadLocalDirectory(_viewModel.LeftPanel, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        await LoadLocalDirectory(_viewModel.RightPanel, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    }

    private void OnConnectionStateChanged(bool connected)
    {
        global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            ConnectionStatusText.Text = connected ? "Connected" : "Disconnected";
            ConnectionStatusText.Foreground = connected
                ? new global::Avalonia.Media.SolidColorBrush(global::Avalonia.Media.Color.FromRgb(0xA6, 0xE3, 0xA1))
                : new global::Avalonia.Media.SolidColorBrush(global::Avalonia.Media.Color.FromRgb(0xF3, 0x8B, 0xA8));
            ConnectionDot.Classes.Set(connected ? "ConnectedDot" : "DisconnectedDot", true);
            ConnectionDot.Classes.Set(connected ? "DisconnectedDot" : "ConnectedDot", false);
            _viewModel.IsConnected = connected;
        });
    }

    private void UpdateActivePanelHighlight()
    {
        if (_viewModel.ActivePanel == ActivePanel.Left)
        {
            LeftPanelBorder.Classes.Set("ActivePanelBorder", true);
            LeftPanelBorder.Classes.Set("PanelBorder", false);
            RightPanelBorder.Classes.Set("PanelBorder", true);
            RightPanelBorder.Classes.Set("ActivePanelBorder", false);
        }
        else
        {
            RightPanelBorder.Classes.Set("ActivePanelBorder", true);
            RightPanelBorder.Classes.Set("PanelBorder", false);
            LeftPanelBorder.Classes.Set("PanelBorder", true);
            LeftPanelBorder.Classes.Set("ActivePanelBorder", false);
        }
    }

    private void UpdateLeftStatus()
    {
        LeftFileCount.Text = $"{_viewModel.LeftPanel.Files.Count} items";
        LeftTotalSize.Text = FormatTotalSize(_viewModel.LeftPanel.Files);
    }

    private void UpdateRightStatus()
    {
        RightFileCount.Text = $"{_viewModel.RightPanel.Files.Count} items";
        RightTotalSize.Text = FormatTotalSize(_viewModel.RightPanel.Files);
    }

    private static string FormatTotalSize(ObservableCollection<FileEntryViewModel> files)
    {
        var total = files.Where(f => !f.IsDirectory).Sum(f => f.Size);
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = total;
        int idx = 0;
        while (size >= 1024 && idx < units.Length - 1) { size /= 1024; idx++; }
        return $"{size:0.##} {units[idx]}";
    }

    private async Task LoadLocalDirectory(PanelViewModel panel, string path)
    {
        panel.IsLoading = true;
        try
        {
            var entries = new List<FileEntryViewModel>();
            if (System.IO.Path.GetDirectoryName(path) is not null && System.IO.Path.GetDirectoryName(path) != path)
            {
                entries.Add(new FileEntryViewModel(new FileEntry
                {
                    Path = System.IO.Path.GetDirectoryName(path)!,
                    Name = "..",
                    IsDirectory = true,
                }));
            }

            var dir = new DirectoryInfo(path);
            foreach (var sub in dir.GetDirectories().OrderBy(d => d.Name))
            {
                try
                {
                    var fe = FileEntry.FromFileInfo(sub, Environment.UserName, "users");
                    entries.Add(new FileEntryViewModel(fe));
                }
                catch { }
            }

            foreach (var file in dir.GetFiles().OrderBy(f => f.Name))
            {
                try
                {
                    var fe = FileEntry.FromFileInfo(file, Environment.UserName, "users");
                    entries.Add(new FileEntryViewModel(fe));
                }
                catch { }
            }

            panel.SetFiles(entries);
            panel.NavigateTo(path);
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

    private async void OnLeftDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (LeftFileList.SelectedItem is FileEntryViewModel entry && entry.IsDirectory)
        {
            await LoadLocalDirectory(_viewModel.LeftPanel, entry.Path);
        }
    }

    private async void OnRightDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (RightFileList.SelectedItem is FileEntryViewModel entry && entry.IsDirectory)
        {
            await LoadLocalDirectory(_viewModel.RightPanel, entry.Path);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        switch (e.Key)
        {
            case Key.F5:
                e.Handled = true;
                InitiateCopy();
                break;
            case Key.F6:
                e.Handled = true;
                InitiateMove();
                break;
            case Key.F7:
                e.Handled = true;
                InitiateMkdir();
                break;
            case Key.F8:
                e.Handled = true;
                InitiateDelete();
                break;
            case Key.F10:
                e.Handled = true;
                Close();
                break;
            case Key.Tab:
                e.Handled = true;
                _viewModel.ToggleActiveCommand.Execute(null);
                if (_viewModel.ActivePanel == ActivePanel.Left)
                    LeftFileList.Focus();
                else
                    RightFileList.Focus();
                break;
        }
    }

    private void InitiateCopy()
    {
        var active = _viewModel.Active;
        var inactive = _viewModel.Inactive;
        var selected = active.Files.Where(f => f.IsSelected).ToList();
        if (selected.Count == 0)
        {
            if ((active == _viewModel.LeftPanel ? LeftFileList : RightFileList).SelectedItem is FileEntryViewModel fe)
                selected = [fe];
        }
        if (selected.Count == 0) return;
    }

    private void InitiateMove()
    {
    }

    private async void InitiateMkdir()
    {
        var panel = _viewModel.Active;
        var parent = panel.CurrentPath;
        if (string.IsNullOrEmpty(parent)) return;

        var dialog = new Window
        {
            Title = "Create Directory",
            Width = 300,
            Height = 120,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        var tb = new TextBox { PlaceholderText = "Directory name", Margin = new Thickness(10) };
        var btn = new Button { Content = "Create", HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center, Margin = new Thickness(10, 0, 10, 10) };
        btn.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(tb.Text))
            {
                try
                {
                    System.IO.Directory.CreateDirectory(System.IO.Path.Combine(parent, tb.Text));
                    dialog.Close();
                    _ = LoadLocalDirectory(panel, parent);
                }
                catch { }
            }
        };

        var stack = new StackPanel();
        stack.Children.Add(tb);
        stack.Children.Add(btn);
        dialog.Content = stack;

        await dialog.ShowDialog(this);
    }

    private async void InitiateDelete()
    {
        var panel = _viewModel.Active;
        var selected = panel.Files.Where(f => f.IsSelected).ToList();
        if (selected.Count == 0)
        {
            if ((panel == _viewModel.LeftPanel ? LeftFileList : RightFileList).SelectedItem is FileEntryViewModel fe)
                selected = [fe];
        }
        if (selected.Count == 0) return;

        foreach (var item in selected)
        {
            try
            {
                if (item.IsDirectory)
                    System.IO.Directory.Delete(item.Path, true);
                else
                    System.IO.File.Delete(item.Path);
            }
            catch { }
        }

        await LoadLocalDirectory(panel, panel.CurrentPath);
    }
}