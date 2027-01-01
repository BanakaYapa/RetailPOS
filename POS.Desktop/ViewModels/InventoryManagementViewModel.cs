using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using Microsoft.EntityFrameworkCore;
using ReactiveUI;
using POS.Core.Data;
using POS.Core.Models;

namespace POS.Desktop.ViewModels;

public class InventoryManagementViewModel : ViewModelBase
{
    private List<Product> _allProducts = new();

    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<string> StockLogAuditList { get; } = new();

    private string _searchFilter = string.Empty;
    public string SearchFilter
    {
        get => _searchFilter;
        set
        {
            this.RaiseAndSetIfChanged(ref _searchFilter, value);
            ApplyFilter();
        }
    }

    private Product? _selectedProduct;
    public Product? SelectedProduct
    {
        get => _selectedProduct;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedProduct, value);
            LoadSelectedProductIntoForm();
        }
    }

    // Form Binding Fields
    private int _formProductId;
    public int FormProductId
    {
        get => _formProductId;
        set => this.RaiseAndSetIfChanged(ref _formProductId, value);
    }

    private string _formName = string.Empty;
    public string FormName
    {
        get => _formName;
        set => this.RaiseAndSetIfChanged(ref _formName, value);
    }

    private string _formBarcode = string.Empty;
    public string FormBarcode
    {
        get => _formBarcode;
        set => this.RaiseAndSetIfChanged(ref _formBarcode, value);
    }

    private string _formCategory = "General";
    public string FormCategory
    {
        get => _formCategory;
        set => this.RaiseAndSetIfChanged(ref _formCategory, value);
    }

    private string _formPrice = string.Empty;
    public string FormPrice
    {
        get => _formPrice;
        set => this.RaiseAndSetIfChanged(ref _formPrice, value);
    }

    private string _formStock = "0";
    public string FormStock
    {
        get => _formStock;
        set
        {
            this.RaiseAndSetIfChanged(ref _formStock, value);
            this.RaisePropertyChanged(nameof(FormStockValue));
        }
    }

    public decimal? FormStockValue
    {
        get => int.TryParse(_formStock, out var v) ? v : 0;
        set => FormStock = ((int)Math.Max(0, value ?? 0)).ToString();
    }

    private string _statusFeedback = "Ready.";
    public string StatusFeedback
    {
        get => _statusFeedback;
        set => this.RaiseAndSetIfChanged(ref _statusFeedback, value);
    }

    public bool IsEditing => FormProductId > 0;

    // Quick Adjustment
    private string _adjustQuantity = "10";
    public string AdjustQuantity
    {
        get => _adjustQuantity;
        set
        {
            this.RaiseAndSetIfChanged(ref _adjustQuantity, value);
            this.RaisePropertyChanged(nameof(AdjustQuantityValue));
        }
    }

    public decimal? AdjustQuantityValue
    {
        get => int.TryParse(_adjustQuantity, out var v) ? v : 1;
        set => AdjustQuantity = ((int)Math.Max(1, value ?? 1)).ToString();
    }

    // Commands
    public ReactiveCommand<Unit, Unit> SaveProductCommand { get; }
    public ReactiveCommand<Unit, Unit> ResetFormCommand { get; }
    public ReactiveCommand<Unit, Unit> DeleteProductCommand { get; }
    public ReactiveCommand<Unit, Unit> QuickRestockCommand { get; }
    public ReactiveCommand<Unit, Unit> QuickDamageCommand { get; }

    public InventoryManagementViewModel()
    {
        SaveProductCommand = ReactiveCommand.Create(SaveProduct);
        ResetFormCommand = ReactiveCommand.Create(ResetForm);
        DeleteProductCommand = ReactiveCommand.Create(DeleteSelectedProduct);
        QuickRestockCommand = ReactiveCommand.Create(() => AdjustStock(true));
        QuickDamageCommand = ReactiveCommand.Create(() => AdjustStock(false));

        LoadProducts();
        LoadStockLogs();
    }

    public void LoadProducts()
    {
        using var context = new PosDbContext();
        _allProducts = context.Products
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .ToList();

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        Products.Clear();
        var q = SearchFilter?.Trim();

        var query = string.IsNullOrWhiteSpace(q)
            ? _allProducts
            : _allProducts.Where(p =>
                p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                p.Barcode.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                p.Category.Contains(q, StringComparison.OrdinalIgnoreCase));

        foreach (var item in query)
        {
            Products.Add(item);
        }
    }

    private void LoadSelectedProductIntoForm()
    {
        if (SelectedProduct == null)
        {
            ResetForm();
            return;
        }

        FormProductId = SelectedProduct.Id;
        FormName = SelectedProduct.Name;
        FormBarcode = SelectedProduct.Barcode;
        FormCategory = string.IsNullOrWhiteSpace(SelectedProduct.Category) ? "General" : SelectedProduct.Category;
        FormPrice = SelectedProduct.Price.ToString("F2");
        FormStock = SelectedProduct.StockQuantity.ToString();
        this.RaisePropertyChanged(nameof(IsEditing));
    }

    private void ResetForm()
    {
        FormProductId = 0;
        FormName = string.Empty;
        FormBarcode = string.Empty;
        FormCategory = "General";
        FormPrice = string.Empty;
        FormStock = string.Empty;
        SelectedProduct = null;
        this.RaisePropertyChanged(nameof(IsEditing));
    }

    private void SaveProduct()
    {
        if (string.IsNullOrWhiteSpace(FormName) || string.IsNullOrWhiteSpace(FormBarcode))
        {
            StatusFeedback = "Product name and barcode are required.";
            return;
        }

        if (!decimal.TryParse(FormPrice, out var price) || price < 0)
        {
            StatusFeedback = "Enter a valid positive price.";
            return;
        }

        if (!int.TryParse(FormStock, out var stock) || stock < 0)
        {
            StatusFeedback = "Enter a valid non-negative stock quantity.";
            return;
        }

        using var context = new PosDbContext();

        if (FormProductId == 0)
        {
            // Create
            var existingBarcode = context.Products.FirstOrDefault(p => p.Barcode == FormBarcode.Trim() && p.IsActive);
            if (existingBarcode != null)
            {
                StatusFeedback = $"Barcode '{FormBarcode.Trim()}' is already used by '{existingBarcode.Name}'.";
                return;
            }

            var category = string.IsNullOrWhiteSpace(FormCategory) ? "General" : FormCategory.Trim();
            var newProd = new Product
            {
                Name = FormName.Trim(),
                Barcode = FormBarcode.Trim(),
                Category = category,
                Price = price,
                StockQuantity = stock,
                IsActive = true
            };
            context.Products.Add(newProd);
            context.SaveChanges();

            context.StockLogs.Add(new StockLog
            {
                ProductId = newProd.Id,
                QuantityChanged = stock,
                Reason = "Initial Creation",
                AdjustedBy = "Manager",
                Timestamp = DateTime.Now
            });
            context.SaveChanges();

            StatusFeedback = $"Created new product: {newProd.Name}";
        }
        else
        {
            // Update
            var prod = context.Products.Find(FormProductId);
            if (prod == null)
            {
                StatusFeedback = "Product not found.";
                return;
            }

            var delta = stock - prod.StockQuantity;
            prod.Name = FormName.Trim();
            prod.Barcode = FormBarcode.Trim();
            prod.Category = string.IsNullOrWhiteSpace(FormCategory) ? "General" : FormCategory.Trim();
            prod.Price = price;
            prod.StockQuantity = stock;

            if (delta != 0)
            {
                context.StockLogs.Add(new StockLog
                {
                    ProductId = prod.Id,
                    QuantityChanged = delta,
                    Reason = delta > 0 ? "Manual Stock Correction (+)" : "Manual Stock Correction (-)",
                    AdjustedBy = "Manager",
                    Timestamp = DateTime.Now
                });
            }

            context.SaveChanges();
            StatusFeedback = $"Updated product: {prod.Name}";
        }

        ResetForm();
        LoadProducts();
        LoadStockLogs();
    }

    private void DeleteSelectedProduct()
    {
        if (FormProductId == 0) return;

        using var context = new PosDbContext();
        var prod = context.Products.Find(FormProductId);
        if (prod != null)
        {
            prod.IsActive = false; // Soft delete
            context.SaveChanges();
            StatusFeedback = $"Product '{prod.Name}' marked inactive (deleted).";
        }

        ResetForm();
        LoadProducts();
    }

    private void AdjustStock(bool isRestock)
    {
        if (SelectedProduct == null)
        {
            StatusFeedback = "Select a product from the list first.";
            return;
        }

        if (!int.TryParse(AdjustQuantity, out var qty) || qty <= 0)
        {
            StatusFeedback = "Enter a valid positive adjustment quantity.";
            return;
        }

        var delta = isRestock ? qty : -qty;
        var reason = isRestock ? $"Restock (+{qty})" : $"Damaged / Loss (-{qty})";

        using var context = new PosDbContext();
        var prod = context.Products.Find(SelectedProduct.Id);
        if (prod == null) return;

        prod.StockQuantity = Math.Max(0, prod.StockQuantity + delta);
        context.StockLogs.Add(new StockLog
        {
            ProductId = prod.Id,
            QuantityChanged = delta,
            Reason = reason,
            AdjustedBy = "Manager",
            Timestamp = DateTime.Now
        });
        context.SaveChanges();

        StatusFeedback = $"Adjusted '{prod.Name}' stock. New total: {prod.StockQuantity}";
        LoadProducts();
        LoadStockLogs();
        LoadSelectedProductIntoForm();
    }

    private void LoadStockLogs()
    {
        StockLogAuditList.Clear();
        using var context = new PosDbContext();
        var logs = context.StockLogs
            .Include(l => l.Product)
            .OrderByDescending(l => l.Timestamp)
            .Take(25)
            .ToList();

        foreach (var l in logs)
        {
            var sign = l.QuantityChanged > 0 ? $"+{l.QuantityChanged}" : l.QuantityChanged.ToString();
            StockLogAuditList.Add($"[{l.Timestamp:yyyy-MM-dd HH:mm}] {l.Product?.Name ?? "Item"}: {sign} ({l.Reason})");
        }
    }
}
