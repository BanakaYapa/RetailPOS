using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using POS.Desktop.ViewModels;

namespace POS.Desktop.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
        AttachedToVisualTree += (_, _) => UsernameBox.Focus();
    }

    private void LoginButton_Click(object? sender, RoutedEventArgs e) => AttemptLogin();

    private void PasswordBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { AttemptLogin(); e.Handled = true; }
    }

    private void AttemptLogin()
    {
        if (DataContext is LoginViewModel vm)
        {
            var ok = vm.TryLogin(UsernameBox.Text?.Trim() ?? "", PasswordBox.Text ?? "");
            if (!ok) ErrorText.Text = "Invalid username or password, or account is inactive.";
        }
    }
}
