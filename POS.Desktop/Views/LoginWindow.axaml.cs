using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using POS.Core.Services;
using POS.Desktop.ViewModels;

namespace POS.Desktop.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private void LoginButton_Click(object? sender, RoutedEventArgs e)
    {
        AttemptLogin();
    }

    private void PasswordBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AttemptLogin();
            e.Handled = true;
        }
    }

    private void AttemptLogin()
    {
        var username = UsernameBox.Text?.Trim() ?? string.Empty;
        var password = PasswordBox.Text ?? string.Empty;

        var user = AuthService.Authenticate(username, password);
        if (user != null && user.IsActive)
        {
            var mainWindow = new MainWindow
            {
                DataContext = new MainViewModel(user)
            };
            mainWindow.Show();
            this.Close();
        }
        else
        {
            ErrorText.Text = "Invalid username or password, or account is inactive.";
        }
    }
}
