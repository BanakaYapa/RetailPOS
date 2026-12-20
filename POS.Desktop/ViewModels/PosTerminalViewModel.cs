using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using ReactiveUI;
using POS.Core.Data;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Desktop.ViewModels;

public class CategoryFilterItem : ReactiveObject
{
    public string Name { get; set; } = string.Empty;

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set => this.RaiseAndSetIfChanged(ref _isSelected, value);
    }
}

public class PosTerminalViewModel : ViewModelBase
{
    private const decimal TaxRate = 0.08m;
    private List<Product> _allProducts = new();
    private int _nextHoldId = 1;

    public User CurrentUser { get; }

    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<CategoryFilterItem> Categories { get; } = new();
    public ObservableCollection<CartItem> CartItems { get; } = new();
    public ObservableCollection<HeldOrder> HeldOrders { get; } = new();

    private string _selectedCategory = "All";
    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedCategory, value);
            foreach (var cat in Categories)
            {
                cat.IsSelected = string.Equals(cat.Name, value, StringComparison.OrdinalIgnoreCase);
            }
            FilterProducts();
        }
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

    private string _statusMessage = "Ready to scan or tap an item tile";
    public string StatusMessage
    {
        get => _statusMessage;
        set => this.RaiseAndSetIfChanged(ref _statusMessage, value);
    }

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
        ? "Walk-In Guest"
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

    private string _selectedPaymentMethod = "Cash";
    public string SelectedPaymentMethod
    {
        get => _selectedPaymentMethod;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedPaymentMethod, value);
            this.RaisePropertyChanged(nameof(IsCashPayment));
            this.RaisePropertyChanged(nameof(IsCardPayment));
            CalculateChange();
        }
    }

    public bool IsCashPayment => SelectedPaymentMethod == "Cash";
    public bool IsCardPayment => SelectedPaymentMethod == "Card";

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

    private string _lastReceipt = "Complete a sale to preview thermal receipt...";
    public string LastReceipt
    {
        get => _lastReceipt;
        set => this.RaiseAndSetIfChanged(ref _lastReceipt, value);
    }

    public ReactiveCommand<Product, Unit> AddToCartCommand { get; }
    public ReactiveCommand<CartItem, Unit> IncreaseQuantityCommand { get; }
    public ReactiveCommand<CartItem, Unit> DecreaseQuantityCommand { get; }
    public ReactiveCommand<CartItem, Unit> RemoveFromCartCommand { get; }
    public ReactiveCommand<Unit, Unit> ClearCartCommand { get; }
    public ReactiveCommand<Unit, Unit> HoldCartCommand { get; }
    public ReactiveCommand<HeldOrder, Unit> RecallHeldOrderCommand { get; }
    public ReactiveCommand<Unit, Unit> CheckoutCommand { get; }
    public ReactiveCommand<Unit, Unit> LookupOrAddCustomerCommand { get; }
    public ReactiveCommand<Unit, Unit> ToggleRedeemPointsCommand { get; }
    public ReactiveCommand<Unit, Unit> ClearCustomerCommand { get; }
    public ReactiveCommand<string, Unit> QuickTenderCommand { get; }
    public ReactiveCommand<CategoryFilterItem, Unit> SelectCategoryCommand { get; }

    public PosTerminalViewModel(User user)
    {
        CurrentUser = user;
        LoadProducts();

        AddToCartCommand = ReactiveCommand.Create<Product>(AddProductToCart);
        SelectCategoryCommand = ReactiveCommand.Create<CategoryFilterItem>(cat =>
        {
            if (cat != null) SelectedCategory = cat.Name;
        });

        QuickTenderCommand = ReactiveCommand.Create<string>(preset =>
        {
            SelectedPaymentMethod = "Cash";
            if (preset == "Exact")
                AmountTenderedText = CartTotal.ToString("F2");
            else
                AmountTenderedText = preset;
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
                StatusMessage = $"Attached {existing.Name} ({existing.LoyaltyPoints} pts)";
            }
            else
            {
                var newName = string.IsNullOrWhiteSpace(CustomerNameInput) ? $"Member {phone}" : CustomerNameInput.Trim();
                var created = new Customer
                {
                    PhoneNumber = phone,
                    Name = newName,
                    LoyaltyPoints = 0,
                    IsActive = true
                };
                context.Customers.Add(created);
                context.SaveChanges();
                SelectedCustomer = created;
                StatusMessage = $"Registered new member: {created.Name}";
            }
        });

        ToggleRedeemPointsCommand = ReactiveCommand.Create(() =>
        {
            if (SelectedCustomer == null || SelectedCustomer.LoyaltyPoints < 100)
            {
                StatusMessage = "100 points required for LKR 500.00 loyalty reward.";
                return;
            }
            RedeemPointsApplied = !RedeemPointsApplied;
            StatusMessage = RedeemPointsApplied ? "Applied LKR 500.00 loyalty reward!" : "Removed loyalty reward.";
        });

        ClearCustomerCommand = ReactiveCommand.Create(() =>
        {
            SelectedCustomer = null;
            CustomerPhoneInput = string.Empty;
            CustomerNameInput = string.Empty;
            RedeemPointsApplied = false;
            StatusMessage = "Customer detached.";
        });

        IncreaseQuantityCommand = ReactiveCommand.Create<CartItem>(item =>
        {
            if (item == null) return;
            if (item.Quantity < item.Product.StockQuantity)
            {
                item.Quantity++;
                RecalculateTotals();
                StatusMessage = $"Added {item.Product.Name} (x{item.Quantity})";
            }
            else
            {
                StatusMessage = $"Max stock reached for '{item.Product.Name}'.";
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
        });

        ClearCartCommand = ReactiveCommand.Create(() =>
        {
            CartItems.Clear();
            RedeemPointsApplied = false;
            RecalculateTotals();
            AmountTenderedText = string.Empty;
            ChangeDue = 0;
            StatusMessage = "Order cleared.";
        });

        HoldCartCommand = ReactiveCommand.Create(() =>
        {
            if (!CartItems.Any()) return;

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
            StatusMessage = $"Parked Order #{held.HoldId}";
        });

        RecallHeldOrderCommand = ReactiveCommand.Create<HeldOrder>(held =>
        {
            if (held == null) return;
            CartItems.Clear();
            foreach (var item in held.Items) CartItems.Add(item);
            SelectedCustomer = held.Customer;
            CustomerPhoneInput = held.Customer?.PhoneNumber ?? string.Empty;
            CustomerNameInput = held.Customer?.Name ?? string.Empty;
            DiscountPercent = held.DiscountPercent;
            RedeemPointsApplied = false;
            HeldOrders.Remove(held);
            RecalculateTotals();
            StatusMessage = $"Recalled Order #{held.HoldId}";
        });

        CheckoutCommand = ReactiveCommand.Create(() =>
        {
            if (!CartItems.Any())
            {
                StatusMessage = "Add items to the cart before charging.";
                return;
            }

            decimal tendered = CartTotal;
            if (SelectedPaymentMethod == "Cash")
            {
                if (!decimal.TryParse(AmountTenderedText, out tendered) || tendered < CartTotal)
                {
                    StatusMessage = $"Cash tendered must be at least LKR {CartTotal:N2}.";
                    return;
                }
            }

            Sale completedSale;
            Customer? receiptCustomer = null;

            using (var context = new PosDbContext())
            {
                int pointsRedeemed = RedeemPointsApplied ? 100 : 0;
                int pointsEarned = (int)Math.Floor(CartTotal / 100m);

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
            StatusMessage = $"Sale #{completedSale.Id} settled! Change due: LKR {completedSale.ChangeDue:N2}";

            CartItems.Clear();
            AmountTenderedText = string.Empty;
            DiscountPercent = 0;
            RedeemPointsApplied = false;
            SelectedCustomer = receiptCustomer;
            RecalculateTotals();
            LoadProducts();
        });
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
                StatusMessage = $"Added {product.Name} (x{existingItem.Quantity})";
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
            StatusMessage = $"Added {product.Name}";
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

        StatusMessage = $"No SKU found for '{code}'.";
    }

    private void RecalculateTotals()
    {
        Subtotal = CartItems.Sum(ci => ci.TotalPrice);
        var percentDisc = Subtotal * (DiscountPercent / 100m);
        var loyaltyDisc = RedeemPointsApplied ? 500.00m : 0m;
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

    public void LoadProducts()
    {
        using (var context = new PosDbContext())
        {
            context.Database.EnsureCreated();
            _allProducts = context.Products.Where(p => p.IsActive).ToList();
            
            if (!_allProducts.Any())
            {
                context.Products.Add(new Product { Name = "Wireless Barcode Scanner", Barcode = "123456", Category = "Hardware", Price = 14500.00m, StockQuantity = 10, IsActive = true });
                context.Products.Add(new Product { Name = "Thermal Receipt Printer", Barcode = "654321", Category = "Hardware", Price = 28500.00m, StockQuantity = 5, IsActive = true });
                context.Products.Add(new Product { Name = "POS Cash Drawer Heavy Duty", Barcode = "112233", Category = "Hardware", Price = 18900.00m, StockQuantity = 8, IsActive = true });
                context.Products.Add(new Product { Name = "80mm Thermal Paper (10 Roll)", Barcode = "445566", Category = "Supplies", Price = 3200.00m, StockQuantity = 25, IsActive = true });
                context.SaveChanges();
                _allProducts = context.Products.Where(p => p.IsActive).ToList();
            }
        }
        RebuildCategories();
        FilterProducts();
    }

    private void RebuildCategories()
    {
        var distinct = _allProducts
            .Select(p => string.IsNullOrWhiteSpace(p.Category) ? "General" : p.Category.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c)
            .ToList();

        if (!string.Equals(SelectedCategory, "All", StringComparison.OrdinalIgnoreCase) &&
            !distinct.Any(c => string.Equals(c, SelectedCategory, StringComparison.OrdinalIgnoreCase)))
        {
            _selectedCategory = "All";
            this.RaisePropertyChanged(nameof(SelectedCategory));
        }

        Categories.Clear();
        Categories.Add(new CategoryFilterItem
        {
            Name = "All",
            IsSelected = string.Equals(SelectedCategory, "All", StringComparison.OrdinalIgnoreCase)
        });

        foreach (var cat in distinct)
        {
            Categories.Add(new CategoryFilterItem
            {
                Name = cat,
                IsSelected = string.Equals(SelectedCategory, cat, StringComparison.OrdinalIgnoreCase)
            });
        }
    }

    private void FilterProducts()
    {
        Products.Clear();
        var query = SearchQuery?.Trim();

        IEnumerable<Product> filtered = _allProducts;

        if (!string.Equals(SelectedCategory, "All", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(p =>
                string.Equals(string.IsNullOrWhiteSpace(p.Category) ? "General" : p.Category.Trim(),
                    SelectedCategory, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(query))
        {
            filtered = filtered.Where(p =>
                p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Barcode.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Category.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var p in filtered)
        {
            Products.Add(p);
        }
    }
}
