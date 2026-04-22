using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Connection;

public enum ConnectionStatus { Disconnected, Connecting, Connected, Reconnecting, Failed }

public partial class ConnectionViewModel : ObservableObject
{
    private bool _isConnected;
    private string _hubUrl = string.Empty;
    private DateTimeOffset _connectedAt;
    private Guid _sessionId;
    private TimeSpan? _latency;
    private ConnectionStatus _connectionStatus = ConnectionStatus.Disconnected;
    private string _transportMode = string.Empty;

    public bool IsConnected
    {
        get => _isConnected;
        set => SetProperty(ref _isConnected, value);
    }

    public string HubUrl
    {
        get => _hubUrl;
        set => SetProperty(ref _hubUrl, value);
    }

    public DateTimeOffset ConnectedAt
    {
        get => _connectedAt;
        set => SetProperty(ref _connectedAt, value);
    }

    public Guid SessionId
    {
        get => _sessionId;
        set => SetProperty(ref _sessionId, value);
    }

    public TimeSpan? Latency
    {
        get => _latency;
        set => SetProperty(ref _latency, value);
    }

    public ConnectionStatus ConnectionStatus
    {
        get => _connectionStatus;
        set
        {
            SetProperty(ref _connectionStatus, value);
            IsConnected = value == ConnectionStatus.Connected;
        }
    }

    public string TransportMode
    {
        get => _transportMode;
        set => SetProperty(ref _transportMode, value);
    }

    public event Action<ConnectionStatus>? ConnectionStateChanged;

    [RelayCommand]
    private void Connect()
    {
        ConnectionStatus = ConnectionStatus.Connecting;
        ConnectionStateChanged?.Invoke(ConnectionStatus);
    }

    [RelayCommand]
    private void Disconnect()
    {
        ConnectionStatus = ConnectionStatus.Disconnected;
        ConnectionStateChanged?.Invoke(ConnectionStatus);
    }
}