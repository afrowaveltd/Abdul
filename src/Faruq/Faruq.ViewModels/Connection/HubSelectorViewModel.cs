using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Connection;

public class HubInfo
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public bool IsOnline { get; set; }
    public TimeSpan Latency { get; set; }
    public int ConnectedClients { get; set; }
}

public partial class HubSelectorViewModel : ObservableObject
{
    public ObservableCollection<HubInfo> AvailableHubs { get; } = [];

    private HubInfo? _selectedHub;

    public HubInfo? SelectedHub
    {
        get => _selectedHub;
        set => SetProperty(ref _selectedHub, value);
    }

    [RelayCommand]
    private void SelectHub(HubInfo hub)
    {
        SelectedHub = hub;
    }

    [RelayCommand]
    private async Task TestConnection(HubInfo hub)
    {
        hub.IsOnline = false;
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var client = new System.Net.Http.HttpClient();
            var start = DateTimeOffset.UtcNow;
            await client.GetAsync(hub.Url, cts.Token);
            hub.Latency = DateTimeOffset.UtcNow - start;
            hub.IsOnline = true;
        }
        catch
        {
            hub.IsOnline = false;
        }
    }
}