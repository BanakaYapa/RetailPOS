using System;
using System.Reactive;
using POS.Core.Models;
using POS.Core.Services;
using POS.Desktop.Services;
using ReactiveUI;

namespace POS.Desktop.ViewModels;

public class LoginViewModel : ViewModelBase
{
    private readonly Action<User> _onSuccess;

    public bool IsSystemTheme => ThemeService.CurrentMode == AppThemeMode.System;
    public bool IsLightTheme => ThemeService.CurrentMode == AppThemeMode.Light;
    public bool IsDarkTheme => ThemeService.CurrentMode == AppThemeMode.Dark;

    public ReactiveCommand<string, Unit> SetThemeCommand { get; }

    public LoginViewModel(Action<User> onSuccess)
    {
        _onSuccess = onSuccess;

        SetThemeCommand = ReactiveCommand.Create<string>(modeName =>
        {
            if (Enum.TryParse<AppThemeMode>(modeName, ignoreCase: true, out var mode))
            {
                ThemeService.SetTheme(mode);
            }
        });

        ThemeService.ModeChanged += _ =>
        {
            this.RaisePropertyChanged(nameof(IsSystemTheme));
            this.RaisePropertyChanged(nameof(IsLightTheme));
            this.RaisePropertyChanged(nameof(IsDarkTheme));
        };
    }

    public bool TryLogin(string username, string password)
    {
        var user = AuthService.Authenticate(username, password);
        if (user != null && user.IsActive) { _onSuccess(user); return true; }
        return false;
    }
}

public class ShellViewModel : ViewModelBase
{
    private ViewModelBase _content = null!;
    public ViewModelBase Content
    {
        get => _content;
        set => this.RaiseAndSetIfChanged(ref _content, value);
    }

    public ShellViewModel() { ShowLogin(); }

    public void ShowLogin() => Content = new LoginViewModel(u => Content = new MainViewModel(u, ShowLogin));
}
