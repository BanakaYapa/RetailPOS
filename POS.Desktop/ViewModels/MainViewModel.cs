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

public class CartItem : ReactiveObject
{
    public Product Product { get; set; } = null!;
    
    private int _quantity = 1;
    public int Quantity
    {
        get => _quantity;
        set
        {
            this.RaiseAndSetIfChanged(ref _quantity, value);
            this.RaisePropertyChanged(nameof(TotalPrice));
        }
    }

    public decimal TotalPrice => Product.Price * Quantity;
}

public class HeldOrder
{
    public int HoldId { get; set; }
    public DateTime HeldAt { get; set; }
    public List<CartItem> Items { get; set; } = new();
    public Customer? Customer { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal TotalPreview { get; set; }

    public string Summary => $"#{HoldId} ({HeldAt:HH:mm}) • {(Customer?.Name ?? "Walk-in")} • {Items.Sum(i => i.Quantity)} items (${TotalPreview:F2})";
}

public class MainViewModel : ViewModelBase
{
    private const decimal TaxRate = 0.08m;
    private List<Product> _allProducts = new();
    private int _nextHoldId = 1;

    public User CurrentUser { get; }
    public bool IsManager => string.Equals(CurrentUser.Role, "Manager", StringComparison.OrdinalIgnoreCase);
    public string UserDisplayText => $"Logged in: {CurrentUser.Username} ({CurrentUser.Role})";

    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<CartItem> CartItems { get; } = new();
    public ObservableCollection<HeldOrder> HeldOrders { get; } = new();
    public ObservableCollection<string> RecentStockLogs { get; } = new();

    private string _lowStockBanner = string.Empty;
    public string LowStockBanner
    {
        get => _lowStockBanner;
        set => this.RaiseAndSetIfChanged(ref _lowStockBanner, value);
    }

    private Product? _selectedProduct;
    public Product? SelectedProduct
    {
        get => _selectedProduct;
        set => this.RaiseAndSetIfChanged(ref _selectedProduct, value);
    }

    private string _searchQuery = string.Empty;
    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            this.RaiseAndSetIfChanged(ref _searchQuery, value);
            FilterProducts();
        }
    }

    private string _statusMessage = "Ready to scan or select items.";
    public string StatusMessage
    {
        get => _statusMessage;
        set => this.RaiseAndSetIfChanged(ref _statusMessage, value);
    }

    // Customer Loyalty CRM Properties
    private string _customerPhoneInput = string.Empty;
    public string CustomerPhoneInput
    {
        get => _customerPhoneInput;
        set => this.RaiseAndSetIfChanged(ref _customerPhoneInput, value);
    }

    private string _customerNameInput = string.Empty;
    public string CustomerNameInput
    {
        get => _customerNameInput;
        set => this.RaiseAndSetIfChanged(ref _customerNameInput, value);
    }

    private Customer? _selectedCustomer;
    public Customer? SelectedCustomer
    {
        get => _selectedCustomer;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedCustomer, value);
            this.RaisePropertyChanged(nameof(CustomerStatusText));
            this.RaisePropertyChanged(nameof(CanRedeemPoints));
        }
    }

    public string CustomerStatusText => SelectedCustomer == null
        ? "No customer attached (Walk-in)"
        : $"{SelectedCustomer.Name} • {SelectedCustomer.LoyaltyPoints} pts";

    private bool _redeemPointsApplied;
    public bool RedeemPointsApplied
    {
        get => _redeemPointsApplied;
        set
        {
            this.RaiseAndSetIfChanged(ref _redeemPointsApplied, value);
            RecalculateTotals();
        }
    }

    public bool CanRedeemPoints => SelectedCustomer != null && SelectedCustomer.LoyaltyPoints >= 100;

    // Financial Totals
    private decimal _subtotal;
    public decimal Subtotal
    {
        get => _subtotal;
        set => this.RaiseAndSetIfChanged(ref _subtotal, value);
    }

    private decimal _discountPercent;
    public decimal DiscountPercent
    {
        get => _discountPercent;
        set
        {
            this.RaiseAndSetIfChanged(ref _discountPercent, value);
            RecalculateTotals();
        }
    }

    private decimal _discountAmount;
    public decimal DiscountAmount
    {
        get => _discountAmount;
        set => this.RaiseAndSetIfChanged(ref _discountAmount, value);
    }

    private decimal _taxAmount;
    public decimal TaxAmount
    {
        get => _taxAmount;
        set => this.RaiseAndSetIfChanged(ref _taxAmount, value);
    }

    private decimal _cartTotal;
    public decimal CartTotal
    {
        get => _cartTotal;
        set => this.RaiseAndSetIfChanged(ref _cartTotal, value);
    }

    // Payment Section
    private string _selectedPaymentMethod = "Cash";
    public string SelectedPaymentMethod
    {
        get => _selectedPaymentMethod;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedPaymentMethod, value);
            this.RaisePropertyChanged(nameof(IsCashPayment));
            CalculateChange();
        }
    }

    public bool IsCashPayment => SelectedPaymentMethod == "Cash";

    private string _amountTenderedText = string.Empty;
    public string AmountTenderedText
    {
        get => _amountTenderedText;
        set
        {
            this.RaiseAndSetIfChanged(ref _amountTenderedText, value);
            CalculateChange();
        }
    }

    private decimal _changeDue;
    public decimal ChangeDue
    {
        get => _changeDue;
        set => this.RaiseAndSetIfChanged(ref _changeDue, value);
    }

    private string _lastReceipt = string.Empty;
    public string LastReceipt
    {
        get => _lastReceipt;
        set => this.RaiseAndSetIfChanged(ref _lastReceipt, value);
    }

    // Manager Quick-Add Product Fields
    private string _newProductName = string.Empty;
    public string NewProductName
    {
        get => _newProductName;
        set => this.RaiseAndSetIfChanged(ref _newProductName, value);
    }

    private string _newProductBarcode = string.Empty;
    public string NewProductBarcode
    {
        get => _newProductBarcode;
        set => this.RaiseAndSetIfChanged(ref _newProductBarcode, value);
    }

    private string _newProductPrice = string.Empty;
    public string NewProductPrice
    {
        get => _newProductPrice;
        set => this.RaiseAndSetIfChanged(ref _newProductPrice, value);
    }

    private string _newProductStock = string.Empty;
    public string NewProductStock
    {
        get => _newProductStock;
        set => this.RaiseAndSetIfChanged(ref _newProductStock, value);
    }

    // Refund & Inventory Modal Properties
    private string _refundSaleIdInput = string.Empty;
    public string RefundSaleIdInput
    {
        get => _refundSaleIdInput;
        set => this.RaiseAndSetIfChanged(ref _refundSaleIdInput, value);
    }

    private bool _isInventoryModalOpen;
    public bool IsInventoryModalOpen
    {
        get => _isInventoryModalOpen;
        set => this.RaiseAndSetIfChanged(ref _isInventoryModalOpen, value);
    }

    // Shift Auditing & X/Z Report Properties
    private string _auditReportText = "Click 'Generate X-Report' or 'Generate Z-Report' below to view today's register summary.";
    public string AuditReportText
    {
        get => _auditReportText;
        set => this.RaiseAndSetIfChanged(ref _auditReportText, value);
    }

    private bool _isReportModalOpen;
    public bool IsReportModalOpen
    {
        get => _isReportModalOpen;
        set => this.RaiseAndSetIfChanged(ref _isReportModalOpen, value);
    }

    public ReactiveCommand<Product, Unit> AddToCartCommand { get; }
    public ReactiveCommand<Product, Unit> RestockProductCommand { get; }
    public ReactiveCommand<Product, Unit> MarkDamageCommand { get; }
    public ReactiveCommand<CartItem, Unit> IncreaseQuantityCommand { get; }
    public ReactiveCommand<CartItem, Unit> DecreaseQuantityCommand { get; }
    public ReactiveCommand<CartItem, Unit> RemoveFromCartCommand { get; }
    public ReactiveCommand<Unit, Unit> ClearCartCommand { get; }
    public ReactiveCommand<Unit, Unit> HoldCartCommand { get; }
    public ReactiveCommand<HeldOrder, Unit> RecallHeldOrderCommand { get; }
    public ReactiveCommand<Unit, Unit> CheckoutCommand { get; }
    public ReactiveCommand<Unit, Unit> AddNewProductCommand { get; }

    public ReactiveCommand<Unit, Unit> LookupOrAddCustomerCommand { get; }
    public ReactiveCommand<Unit, Unit> ToggleRedeemPointsCommand { get; }
    public ReactiveCommand<Unit, Unit> ClearCustomerCommand { get; }

    public ReactiveCommand<Unit, Unit> OpenInventoryModalCommand { get; }
    public ReactiveCommand<Unit, Unit> CloseInventoryModalCommand { get; }
    public ReactiveCommand<Unit, Unit> ProcessRefundCommand { get; }

    public ReactiveCommand<Unit, Unit> OpenReportModalCommand { get; }
    public ReactiveCommand<Unit, Unit> CloseReportModalCommand { get; }
    public ReactiveCommand<Unit, Unit> RunXReportCommand { get; }
    public ReactiveCommand<Unit, Unit> RunZReportCommand { get; }
    public ReactiveCommand<Unit, Unit> ExportCsvCommand { get; }

    public MainViewModel() : this(new User { Id = 1, Username = "admin", Role = "Manager" })
    {
    }

    public MainViewModel(User user)
    {
        CurrentUser = user;
        LoadProducts();

        AddToCartCommand = ReactiveCommand.Create<Product>(AddProductToCart);

        RestockProductCommand = ReactiveCommand.Create<Product>(product =>
        {
            if (!IsManager || product == null) return;
            AdjustStock(product.Id, 10, "Restock (+10)");
        });

        MarkDamageCommand = ReactiveCommand.Create<Product>(product =>
        {
            if (!IsManager || product == null || product.StockQuantity <= 0) return;
            AdjustStock(product.Id, -1, "Damaged/Shrinkage (-1)");
        });

        LookupOrAddCustomerCommand = ReactiveCommand.Create(() =>
        {
            var phone = CustomerPhoneInput?.Trim();
            if (string.IsNullOrEmpty(phone))
            {
                StatusMessage = "Enter a customer phone number first.";
                return;
            }

            using var context = new PosDbContext();
            var existing = context.Customers.FirstOrDefault(c => c.PhoneNumber == phone);
            if (existing != null)
            {
                SelectedCustomer = existing;
                CustomerNameInput = existing.Name;
                StatusMessage = $"Customer found: {existing.Name} ({existing.LoyaltyPoints} pts).";
            }
            else
            {
                var newName = string.IsNullOrWhiteSpace(CustomerNameInput) ? $"Customer {phone}" : CustomerNameInput.Trim();
                var created = new Customer
                {
                    PhoneNumber = phone,
                    Name = newName,
                    LoyaltyPoints = 0
                };
                context.Customers.Add(created);
                context.SaveChanges();
                SelectedCustomer = created;
                StatusMessage = $"Registered new customer: {created.Name}.";
            }
        });

        ToggleRedeemPointsCommand = ReactiveCommand.Create(() =>
        {
            if (SelectedCustomer == null || SelectedCustomer.LoyaltyPoints < 100)
            {
                StatusMessage = "Customer needs at least 100 points to redeem $5.00 off.";
                return;
            }
            RedeemPointsApplied = !RedeemPointsApplied;
            StatusMessage = RedeemPointsApplied
                ? "Redeemed 100 loyalty points for $5.00 off!"
                : "Removed loyalty points redemption.";
        });

        ClearCustomerCommand = ReactiveCommand.Create(() =>
        {
            SelectedCustomer = null;
            CustomerPhoneInput = string.Empty;
            CustomerNameInput = string.Empty;
            RedeemPointsApplied = false;
            StatusMessage = "Detached customer from current sale.";
        });

        IncreaseQuantityCommand = ReactiveCommand.Create<CartItem>(item =>
        {
            if (item == null) return;
            if (item.Quantity < item.Product.StockQuantity)
            {
                item.Quantity++;
                RecalculateTotals();
                StatusMessage = $"Added another '{item.Product.Name}'.";
            }
            else
            {
                StatusMessage = $"Max stock ({item.Product.StockQuantity}) reached for '{item.Product.Name}'.";
            }
        });

        DecreaseQuantityCommand = ReactiveCommand.Create<CartItem>(item =>
        {
            if (item == null) return;
            if (item.Quantity > 1)
            {
                item.Quantity--;
                RecalculateTotals();
            }
            else
            {
                CartItems.Remove(item);
                RecalculateTotals();
            }
        });

        RemoveFromCartCommand = ReactiveCommand.Create<CartItem>(item =>
        {
            if (item == null) return;
            CartItems.Remove(item);
            RecalculateTotals();
            StatusMessage = $"Removed '{item.Product.Name}' from cart.";
        });

        ClearCartCommand = ReactiveCommand.Create(() =>
        {
            CartItems.Clear();
            RedeemPointsApplied = false;
            RecalculateTotals();
            AmountTenderedText = string.Empty;
            ChangeDue = 0;
            StatusMessage = "Cart cleared.";
        });

        HoldCartCommand = ReactiveCommand.Create(() =>
        {
            if (!CartItems.Any())
            {
                StatusMessage = "Cart is empty—nothing to hold.";
                return;
            }

            var held = new HeldOrder
            {
                HoldId = _nextHoldId++,
                HeldAt = DateTime.Now,
                Items = CartItems.Select(ci => new CartItem { Product = ci.Product, Quantity = ci.Quantity }).ToList(),
                Customer = SelectedCustomer,
                DiscountPercent = DiscountPercent,
                TotalPreview = CartTotal
            };

            HeldOrders.Add(held);

            CartItems.Clear();
            SelectedCustomer = null;
            CustomerPhoneInput = string.Empty;
            CustomerNameInput = string.Empty;
            DiscountPercent = 0;
            RedeemPointsApplied = false;
            AmountTenderedText = string.Empty;
            RecalculateTotals();

            StatusMessage = $"Order #{held.HoldId} placed on hold.";
        });

        RecallHeldOrderCommand = ReactiveCommand.Create<HeldOrder>(held =>
        {
            if (held == null) return;

            CartItems.Clear();
            foreach (var item in held.Items)
            {
                CartItems.Add(item);
            }

            SelectedCustomer = held.Customer;
            CustomerPhoneInput = held.Customer?.PhoneNumber ?? string.Empty;
            CustomerNameInput = held.Customer?.Name ?? string.Empty;
            DiscountPercent = held.DiscountPercent;
            RedeemPointsApplied = false;

            HeldOrders.Remove(held);
            RecalculateTotals();

            StatusMessage = $"Recalled Held Order #{held.HoldId}.";
        });

        CheckoutCommand = ReactiveCommand.Create(() =>
        {
            if (!CartItems.Any())
            {
                StatusMessage = "Cannot checkout: Cart is empty.";
                return;
            }

            decimal tendered = CartTotal;
            if (SelectedPaymentMethod == "Cash")
            {
                if (!decimal.TryParse(AmountTenderedText, out tendered) || tendered < CartTotal)
                {
                    StatusMessage = $"Insufficient cash tendered. Total is ${CartTotal:F2}.";
                    return;
                }
            }

            Sale completedSale;
            Customer? receiptCustomer = null;

            using (var context = new PosDbContext())
            {
                int pointsRedeemed = RedeemPointsApplied ? 100 : 0;
                int pointsEarned = (int)Math.Floor(CartTotal);

                completedSale = new Sale
                {
                    SaleDate = DateTime.Now,
                    Subtotal = Subtotal,
                    DiscountAmount = DiscountAmount,
                    TaxAmount = TaxAmount,
                    TotalAmount = CartTotal,
                    PaymentMethod = SelectedPaymentMethod,
                    AmountTendered = tendered,
                    ChangeDue = tendered - CartTotal,
                    CustomerId = SelectedCustomer?.Id,
                    PointsRedeemed = pointsRedeemed,
                    PointsEarned = SelectedCustomer != null ? pointsEarned : 0,
                    UserId = CurrentUser.Id
                };

                foreach (var item in CartItems)
                {
                    completedSale.SaleItems.Add(new SaleItem
                    {
                        ProductId = item.Product.Id,
                        Quantity = item.Quantity,
                        UnitPrice = item.Product.Price
                    });

                    var dbProduct = context.Products.Find(item.Product.Id);
                    if (dbProduct != null)
                    {
                        dbProduct.StockQuantity -= item.Quantity;
                    }
                }

                if (SelectedCustomer != null)
                {
                    var dbCustomer = context.Customers.Find(SelectedCustomer.Id);
                    if (dbCustomer != null)
                    {
                        dbCustomer.LoyaltyPoints = Math.Max(0, dbCustomer.LoyaltyPoints - pointsRedeemed + pointsEarned);
                        receiptCustomer = dbCustomer;
                    }
                }

                context.Sales.Add(completedSale);
                context.SaveChanges();

                foreach (var si in completedSale.SaleItems)
                {
                    si.Product = context.Products.Find(si.ProductId)!;
                }
            }

            LastReceipt = ReceiptService.GenerateReceipt(completedSale, CurrentUser.Username, receiptCustomer);
            StatusMessage = $"Sale #{completedSale.Id} complete! Change: ${completedSale.ChangeDue:F2}";

            CartItems.Clear();
            AmountTenderedText = string.Empty;
            DiscountPercent = 0;
            RedeemPointsApplied = false;
            SelectedCustomer = receiptCustomer;
            RecalculateTotals();
            LoadProducts();
        });

        AddNewProductCommand = ReactiveCommand.Create(() =>
        {
            if (!IsManager) return;
            if (string.IsNullOrWhiteSpace(NewProductName) || string.IsNullOrWhiteSpace(NewProductBarcode)) return;
            if (!decimal.TryParse(NewProductPrice, out var price) || !int.TryParse(NewProductStock, out var stock)) return;

            using (var context = new PosDbContext())
            {
                var prod = new Product
                {
                    Name = NewProductName.Trim(),
                    Barcode = NewProductBarcode.Trim(),
                    Price = price,
                    StockQuantity = stock
                };
                context.Products.Add(prod);
                context.SaveChanges();

                context.StockLogs.Add(new StockLog
                {
                    ProductId = prod.Id,
                    QuantityChanged = stock,
                    Reason = "Initial Stock",
                    AdjustedBy = CurrentUser.Username,
                    Timestamp = DateTime.Now
                });
                context.SaveChanges();
            }

            StatusMessage = $"Added product: {NewProductName.Trim()}";
            NewProductName = string.Empty;
            NewProductBarcode = string.Empty;
            NewProductPrice = string.Empty;
            NewProductStock = string.Empty;

            LoadProducts();
        });

        OpenInventoryModalCommand = ReactiveCommand.Create(() =>
        {
            if (!IsManager) return;
            LoadStockLogs();
            IsInventoryModalOpen = true;
        });

        CloseInventoryModalCommand = ReactiveCommand.Create(() =>
        {
            IsInventoryModalOpen = false;
        });

        ProcessRefundCommand = ReactiveCommand.Create(() =>
        {
            if (!IsManager) return;
            if (!int.TryParse(RefundSaleIdInput?.Trim(), out var saleId))
            {
                StatusMessage = "Enter a valid numeric Sale/Receipt ID.";
                return;
            }

            using (var context = new PosDbContext())
            {
                var sale = context.Sales
                    .Include(s => s.SaleItems)
                    .FirstOrDefault(s => s.Id == saleId);

                if (sale == null)
                {
                    StatusMessage = $"Sale #{saleId} not found.";
                    return;
                }

                if (sale.IsRefunded)
                {
                    StatusMessage = $"Sale #{saleId} has already been refunded.";
                    return;
                }

                sale.IsRefunded = true;

                foreach (var item in sale.SaleItems)
                {
                    var product = context.Products.Find(item.ProductId);
                    if (product != null)
                    {
                        product.StockQuantity += item.Quantity;
                        context.StockLogs.Add(new StockLog
                        {
                            ProductId = product.Id,
                            QuantityChanged = item.Quantity,
                            Reason = $"Refund Sale #{sale.Id}",
                            AdjustedBy = CurrentUser.Username,
                            Timestamp = DateTime.Now
                        });
                    }
                }

                context.SaveChanges();
                StatusMessage = $"Refunded Sale #{sale.Id} (${sale.TotalAmount:F2}) and restored stock!";
            }

            RefundSaleIdInput = string.Empty;
            LoadProducts();
            LoadStockLogs();
        });

        OpenReportModalCommand = ReactiveCommand.Create(() =>
        {
            if (!IsManager) return;
            IsReportModalOpen = true;
        });

        CloseReportModalCommand = ReactiveCommand.Create(() =>
        {
            IsReportModalOpen = false;
        });

        RunXReportCommand = ReactiveCommand.Create(() =>
        {
            if (!IsManager) return;
            var startOfDay = DateTime.Today;
            var endOfDay = DateTime.Today.AddDays(1).AddTicks(-1);
            var data = ReportService.GenerateShiftData(startOfDay, endOfDay, "X-Report");
            AuditReportText = ReportService.FormatReport(data, CurrentUser.Username);
            StatusMessage = "X-Report (Mid-day snapshot) generated.";
        });

        RunZReportCommand = ReactiveCommand.Create(() =>
        {
            if (!IsManager) return;
            var startOfDay = DateTime.Today;
            var endOfDay = DateTime.Today.AddDays(1).AddTicks(-1);
            var data = ReportService.GenerateShiftData(startOfDay, endOfDay, "Z-Report");
            AuditReportText = ReportService.FormatReport(data, CurrentUser.Username);
            StatusMessage = "Z-Report (End-of-day closure) generated & saved to disk.";
        });

        ExportCsvCommand = ReactiveCommand.Create(() =>
        {
            if (!IsManager) return;
            var folder = CsvExportService.ExportSalesAndInventory();
            AuditReportText = $"CSV Export Complete!\n\nSaved Sales & Inventory CSV files to:\n{folder}";
            StatusMessage = "Exported Sales & Inventory CSV files!";
        });
    }

    private void AdjustStock(int productId, int delta, string reason)
    {
        using (var context = new PosDbContext())
        {
            var dbProduct = context.Products.Find(productId);
            if (dbProduct == null) return;

            dbProduct.StockQuantity = Math.Max(0, dbProduct.StockQuantity + delta);
            context.StockLogs.Add(new StockLog
            {
                ProductId = dbProduct.Id,
                QuantityChanged = delta,
                Reason = reason,
                AdjustedBy = CurrentUser.Username,
                Timestamp = DateTime.Now
            });
            context.SaveChanges();
            StatusMessage = $"Updated '{dbProduct.Name}' stock ({reason}). New stock: {dbProduct.StockQuantity}";
        }
        LoadProducts();
        LoadStockLogs();
    }

    private void LoadStockLogs()
    {
        RecentStockLogs.Clear();
        using var context = new PosDbContext();
        var logs = context.StockLogs
            .Include(l => l.Product)
            .OrderByDescending(l => l.Timestamp)
            .Take(25)
            .ToList();

        foreach (var l in logs)
        {
            var sign = l.QuantityChanged > 0 ? $"+{l.QuantityChanged}" : l.QuantityChanged.ToString();
            RecentStockLogs.Add($"[{l.Timestamp:HH:mm:ss}] {l.Product?.Name ?? "Item"}: {sign} ({l.Reason}) by {l.AdjustedBy}");
        }
    }

    public void AddProductToCart(Product? product)
    {
        if (product == null) return;
        if (product.StockQuantity <= 0)
        {
            StatusMessage = $"'{product.Name}' is out of stock!";
            return;
        }

        var existingItem = CartItems.FirstOrDefault(ci => ci.Product.Id == product.Id);
        if (existingItem != null)
        {
            if (existingItem.Quantity < product.StockQuantity)
            {
                existingItem.Quantity++;
                RecalculateTotals();
                StatusMessage = $"Added '{product.Name}' (x{existingItem.Quantity}).";
            }
            else
            {
                StatusMessage = $"Max stock reached for '{product.Name}'.";
            }
        }
        else
        {
            CartItems.Add(new CartItem { Product = product, Quantity = 1 });
            RecalculateTotals();
            StatusMessage = $"Added '{product.Name}' to cart.";
        }
    }

    public void ProcessBarcodeScan(string? input)
    {
        var code = input?.Trim();
        if (string.IsNullOrEmpty(code)) return;

        var exactMatch = _allProducts.FirstOrDefault(p => string.Equals(p.Barcode, code, StringComparison.OrdinalIgnoreCase));
        if (exactMatch != null)
        {
            AddProductToCart(exactMatch);
            SearchQuery = string.Empty;
            return;
        }

        if (Products.Count == 1)
        {
            AddProductToCart(Products[0]);
            SearchQuery = string.Empty;
            return;
        }

        StatusMessage = $"No product found for '{code}'.";
    }

    private void RecalculateTotals()
    {
        Subtotal = CartItems.Sum(ci => ci.TotalPrice);
        var percentDisc = Subtotal * (DiscountPercent / 100m);
        var loyaltyDisc = RedeemPointsApplied ? 5.00m : 0m;
        DiscountAmount = Math.Min(Subtotal, percentDisc + loyaltyDisc);
        
        var discountedSubtotal = Subtotal - DiscountAmount;
        TaxAmount = discountedSubtotal * TaxRate;
        CartTotal = discountedSubtotal + TaxAmount;
        CalculateChange();
    }

    private void CalculateChange()
    {
        if (SelectedPaymentMethod == "Cash" && decimal.TryParse(AmountTenderedText, out var tendered))
        {
            ChangeDue = Math.Max(0, tendered - CartTotal);
        }
        else
        {
            ChangeDue = 0;
        }
    }

    private void LoadProducts()
    {
        using (var context = new PosDbContext())
        {
            context.Database.EnsureCreated();
            _allProducts = context.Products.ToList();
            
            if (!_allProducts.Any())
            {
                context.Products.Add(new Product { Name = "Wireless Barcode Scanner", Barcode = "123456", Price = 75.00m, StockQuantity = 10 });
                context.Products.Add(new Product { Name = "Thermal Receipt Printer", Barcode = "654321", Price = 120.00m, StockQuantity = 5 });
                context.SaveChanges();
                _allProducts = context.Products.ToList();
            }
        }

        var lowCount = _allProducts.Count(p => p.StockQuantity <= 5);
        LowStockBanner = lowCount > 0 ? $"⚠️ {lowCount} Low-Stock Item(s)" : "✓ Stock Levels Healthy";

        FilterProducts();
    }

    private void FilterProducts()
    {
        Products.Clear();
        var query = SearchQuery?.Trim();

        var filtered = string.IsNullOrEmpty(query)
            ? _allProducts
            : _allProducts.Where(p =>
                p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Barcode.Contains(query, StringComparison.OrdinalIgnoreCase));

        foreach (var p in filtered)
        {
            Products.Add(p);
        }
    }
}