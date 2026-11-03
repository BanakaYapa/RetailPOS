using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using POS.Desktop.ViewModels;

namespace POS.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void BarcodeSearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainViewModel vm)
        {
            vm.ProcessBarcodeScan(BarcodeSearchBox.Text);
            e.Handled = true;
        }
    }

    private void Discount0_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.DiscountPercent = 0;
    }

    private void Discount5_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.DiscountPercent = 5;
    }

    private void Discount10_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.DiscountPercent = 10;
    }

    private void Discount15_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.DiscountPercent = 15;
    }

    private void CashMode_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.SelectedPaymentMethod = "Cash";
    }

    private void CardMode_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.SelectedPaymentMethod = "Card";
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        var loginWindow = new LoginWindow();
        loginWindow.Show();
        this.Close();
    }
}
