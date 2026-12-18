using System;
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
        AttachedToVisualTree += (_, _) => BarcodeBox.Focus();
    }

    private void TerminalRoot_KeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not PosTerminalViewModel vm) return;

        switch (e.Key)
        {
            case Key.F2:
                BarcodeBox.Focus();
                BarcodeBox.SelectAll();
                e.Handled = true;
                break;

            case Key.F12:
                ((System.Windows.Input.ICommand)vm.CheckoutCommand).Execute(null);
                e.Handled = true;
                break;

            case Key.Escape:
                vm.SearchQuery = string.Empty;
                BarcodeBox.Focus();
                e.Handled = true;
                break;
        }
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
