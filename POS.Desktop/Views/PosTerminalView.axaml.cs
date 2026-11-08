using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using POS.Desktop.ViewModels;

namespace POS.Desktop.Views;

public partial class PosTerminalView : UserControl
{
    public PosTerminalView()
    {
        InitializeComponent();
    }

    private void BarcodeBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is PosTerminalViewModel vm)
        {
            vm.ProcessBarcodeScan(BarcodeBox.Text);
            e.Handled = true;
        }
    }

    private void CashBtn_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PosTerminalViewModel vm) vm.SelectedPaymentMethod = "Cash";
    }

    private void CardBtn_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PosTerminalViewModel vm) vm.SelectedPaymentMethod = "Card";
    }
}
