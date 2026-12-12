using POS.Core.Models;
using POS.Core.Services;
using ReactiveUI;

namespace POS.Desktop.ViewModels;

public class LoginViewModel : ViewModelBase
{
    private readonly System.Action<User> _onSuccess;
    public LoginViewModel(System.Action<User> onSuccess) { _onSuccess = onSuccess; }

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
