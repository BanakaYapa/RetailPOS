using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using Microsoft.EntityFrameworkCore;
using ReactiveUI;
using POS.Core.Data;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Desktop.ViewModels;

public class SaleHistoryRow
{
    public Sale Sale { get; init; } = null!;
    public int Id => Sale.Id;
    public string ReceiptNumber => $"#{Sale.Id:D6}";
    public string DateText => Sale.SaleDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
    public string CashierName => Sale.User?.Username ?? "Unknown";
    public string CustomerDisplay => Sale.Customer != null
        ? $"{Sale.Customer.Name} ({Sale.Customer.PhoneNumber})"
        : "Walk-In Guest";
    public string PaymentMethod => Sale.PaymentMethod;
    public int ItemCount => Sale.SaleItems.Sum(i => i.Quantity);
    public string ItemCountText => ItemCount == 1 ? "1 item" : $"{ItemCount} items";
    public decimal TotalAmount => Sale.TotalAmount;
    public bool IsRefunded => Sale.IsRefunded;
    public string StatusBadge => Sale.IsRefunded ? "REFUNDED" : "COMPLETED";
}

public class SalesHistoryViewModel : ViewModelBase
{
    private readonly User _currentUser;
    private List<SaleHistoryRow> _allSales = new();

    public ObservableCollection<SaleHistoryRow> Sales { get; } = new();

    public bool IsManager => string.Equals(_currentUser.Role, "Manager", StringComparison.OrdinalIgnoreCase);

    private string _searchQuery = string.Empty;
    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            this.RaiseAndSetIfChanged(ref _searchQuery, value);
            ApplyFilter();
        }
    }

    private string _statusFilter = "All";
    public string StatusFilter
    {
        get => _statusFilter;
        set
        {
            this.RaiseAndSetIfChanged(ref _statusFilter, value);
            this.RaisePropertyChanged(nameof(IsAllFilter));
            this.RaisePropertyChanged(nameof(IsCompletedFilter));
            this.RaisePropertyChanged(nameof(IsRefundedFilter));
            ApplyFilter();
        }
    }

    public bool IsAllFilter => StatusFilter == "All";
    public bool IsCompletedFilter => StatusFilter == "Completed";
    public bool IsRefundedFilter => StatusFilter == "Refunded";

    private SaleHistoryRow? _selectedSale;
    public SaleHistoryRow? SelectedSale
    {
        get => _selectedSale;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedSale, value);
            this.RaisePropertyChanged(nameof(HasSelection));
            this.RaisePropertyChanged(nameof(CanRefundSelected));
            UpdateReceiptPreview();
        }
    }

    public bool HasSelection => SelectedSale != null;
    public bool CanRefundSelected => IsManager && SelectedSale != null && !SelectedSale.IsRefunded;

    private string _receiptPreview = "Select a transaction on the left to inspect or reprint its receipt.";
    public string ReceiptPreview
    {
        get => _receiptPreview;
        set => this.RaiseAndSetIfChanged(ref _receiptPreview, value);
    }

    private string _statusMessage = "Ready.";
    public string StatusMessage
    {
        get => _statusMessage;
        set => this.RaiseAndSetIfChanged(ref _statusMessage, value);
    }

    public ReactiveCommand<Unit, Unit> RefreshCommand { get; }
    public ReactiveCommand<string, Unit> SetStatusFilterCommand { get; }
    public ReactiveCommand<Unit, Unit> ReprintReceiptCommand { get; }
    public ReactiveCommand<Unit, Unit> RefundSelectedCommand { get; }

    public SalesHistoryViewModel(User currentUser)
    {
        _currentUser = currentUser;

        RefreshCommand = ReactiveCommand.Create(LoadSales);
        SetStatusFilterCommand = ReactiveCommand.Create<string>(filter => StatusFilter = filter);
        ReprintReceiptCommand = ReactiveCommand.Create(ReprintSelectedReceipt);
        RefundSelectedCommand = ReactiveCommand.Create(RefundSelectedSale);

        LoadSales();
    }

    public void LoadSales()
    {
        var previousSelectedId = SelectedSale?.Id;

        using var context = new PosDbContext();
        var records = context.Sales
            .Include(s => s.User)
            .Include(s => s.Customer)
            .Include(s => s.SaleItems)
                .ThenInclude(si => si.Product)
            .OrderByDescending(s => s.SaleDate)
            .Take(250)
            .ToList();

        _allSales = records.Select(s => new SaleHistoryRow { Sale = s }).ToList();
        ApplyFilter();

        if (previousSelectedId.HasValue)
        {
            SelectedSale = Sales.FirstOrDefault(r => r.Id == previousSelectedId.Value);
        }
        else if (Sales.Count > 0)
        {
            SelectedSale = Sales[0];
        }

        StatusMessage = $"Loaded {_allSales.Count} recent transaction(s).";
    }

    private void ApplyFilter()
    {
        Sales.Clear();
        IEnumerable<SaleHistoryRow> query = _allSales;

        if (StatusFilter == "Completed")
        {
            query = query.Where(r => !r.IsRefunded);
        }
        else if (StatusFilter == "Refunded")
        {
            query = query.Where(r => r.IsRefunded);
        }

        var q = SearchQuery?.Trim();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var normalizedId = q.TrimStart('#', '0');
            query = query.Where(r =>
                r.ReceiptNumber.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(normalizedId) && r.Id.ToString().Contains(normalizedId, StringComparison.OrdinalIgnoreCase)) ||
                r.CustomerDisplay.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                r.CashierName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                r.PaymentMethod.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var row in query)
        {
            Sales.Add(row);
        }
    }

    private void UpdateReceiptPreview()
    {
        if (SelectedSale == null)
        {
            ReceiptPreview = "Select a transaction on the left to inspect or reprint its receipt.";
            return;
        }

        ReceiptPreview = ReceiptService.GenerateReceipt(
            SelectedSale.Sale,
            SelectedSale.CashierName,
            SelectedSale.Sale.Customer,
            saveToDisk: false);
    }

    private void ReprintSelectedReceipt()
    {
        if (SelectedSale == null)
        {
            StatusMessage = "Select a sale first to reprint.";
            return;
        }

        ReceiptPreview = ReceiptService.GenerateReceipt(
            SelectedSale.Sale,
            SelectedSale.CashierName,
            SelectedSale.Sale.Customer,
            saveToDisk: true);

        StatusMessage = $"Reprinted receipt {SelectedSale.ReceiptNumber} and saved copy to Receipts folder.";
    }

    private void RefundSelectedSale()
    {
        if (SelectedSale == null || !IsManager) return;

        var (success, message) = SaleService.RefundSale(SelectedSale.Id, _currentUser.Username);
        StatusMessage = message;
        if (success)
        {
            LoadSales();
        }
    }
}
