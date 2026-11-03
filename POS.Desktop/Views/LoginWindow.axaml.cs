using Avalonia.Controls;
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

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        var username = UsernameBox.Text?.Trim();
        var password = PasswordBox.Text?.Trim();

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            ErrorText.Text = "Please enter both username and password.";
            return;
        }

        var authenticatedUser = AuthService.Authenticate(username, password);
        if (authenticatedUser != null)
        {
            var mainWindow = new MainWindow
            {
                DataContext = new MainViewModel(authenticatedUser)
            };
            mainWindow.Show();
            this.Close();
        }
        else
        {
            ErrorText.Text = "Invalid username or password.";
        }
    }
}
