using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Connection;

public partial class LoginViewModel : ObservableObject
{
    private string _username = string.Empty;
    private string _password = string.Empty;
    private string _domain = string.Empty;
    private string _hubUrl = string.Empty;
    private bool _isAuthenticating;
    private string? _authError;
    private bool _rememberCredentials;

    public string Username
    {
        get => _username;
        set => SetProperty(ref _username, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string Domain
    {
        get => _domain;
        set => SetProperty(ref _domain, value);
    }

    public string HubUrl
    {
        get => _hubUrl;
        set => SetProperty(ref _hubUrl, value);
    }

    public bool IsAuthenticating
    {
        get => _isAuthenticating;
        set => SetProperty(ref _isAuthenticating, value);
    }

    public string? AuthError
    {
        get => _authError;
        set => SetProperty(ref _authError, value);
    }

    public bool RememberCredentials
    {
        get => _rememberCredentials;
        set => SetProperty(ref _rememberCredentials, value);
    }

    [RelayCommand]
    private void Login()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            AuthError = "Username and password are required.";
            return;
        }

        IsAuthenticating = true;
        AuthError = null;
    }
}