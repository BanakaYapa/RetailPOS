using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using ReactiveUI;
using POS.Core.Data;
using POS.Core.Models;

namespace POS.Desktop.ViewModels;

public class CustomerManagementViewModel : ViewModelBase
{
    private List<Customer> _allCustomers = new();

    public ObservableCollection<Customer> Customers { get; } = new();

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

    private Customer? _selectedCustomer;
    public Customer? SelectedCustomer
    {
        get => _selectedCustomer;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedCustomer, value);
            LoadSelectedCustomerIntoForm();
        }
    }

    // Form fields
    private int _formCustomerId;
    public int FormCustomerId
    {
        get => _formCustomerId;
        set => this.RaiseAndSetIfChanged(ref _formCustomerId, value);
    }

    private string _formName = string.Empty;
    public string FormName
    {
        get => _formName;
        set => this.RaiseAndSetIfChanged(ref _formName, value);
    }

    private string _formPhone = string.Empty;
    public string FormPhone
    {
        get => _formPhone;
        set => this.RaiseAndSetIfChanged(ref _formPhone, value);
    }

    private string _formPoints = "0";
    public string FormPoints
    {
        get => _formPoints;
        set
        {
            this.RaiseAndSetIfChanged(ref _formPoints, value);
            this.RaisePropertyChanged(nameof(FormPointsValue));
        }
    }

    public decimal? FormPointsValue
    {
        get => int.TryParse(_formPoints, out var v) ? v : 0;
        set => FormPoints = ((int)Math.Max(0, value ?? 0)).ToString();
    }

    private string _statusFeedback = "Ready.";
    public string StatusFeedback
    {
        get => _statusFeedback;
        set => this.RaiseAndSetIfChanged(ref _statusFeedback, value);
    }

    public bool IsEditing => FormCustomerId > 0;

    // Direct points adjustment field
    private string _pointsAdjustmentDelta = "50";
    public string PointsAdjustmentDelta
    {
        get => _pointsAdjustmentDelta;
        set
        {
            this.RaiseAndSetIfChanged(ref _pointsAdjustmentDelta, value);
            this.RaisePropertyChanged(nameof(PointsAdjustmentDeltaValue));
        }
    }

    public decimal? PointsAdjustmentDeltaValue
    {
        get => int.TryParse(_pointsAdjustmentDelta, out var v) ? v : 1;
        set => PointsAdjustmentDelta = ((int)Math.Max(1, value ?? 1)).ToString();
    }

    // Commands
    public ReactiveCommand<Unit, Unit> SaveCustomerCommand { get; }
    public ReactiveCommand<Unit, Unit> ResetFormCommand { get; }
    public ReactiveCommand<Unit, Unit> DeleteCustomerCommand { get; }
    public ReactiveCommand<Unit, Unit> AddPointsCommand { get; }
    public ReactiveCommand<Unit, Unit> DeductPointsCommand { get; }

    public CustomerManagementViewModel()
    {
        SaveCustomerCommand = ReactiveCommand.Create(SaveCustomer);
        ResetFormCommand = ReactiveCommand.Create(ResetForm);
        DeleteCustomerCommand = ReactiveCommand.Create(DeleteSelectedCustomer);
        AddPointsCommand = ReactiveCommand.Create(() => AdjustPoints(true));
        DeductPointsCommand = ReactiveCommand.Create(() => AdjustPoints(false));

        LoadCustomers();
    }

    public void LoadCustomers()
    {
        using var context = new PosDbContext();
        _allCustomers = context.Customers
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToList();

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        Customers.Clear();
        var q = SearchFilter?.Trim();

        var query = string.IsNullOrWhiteSpace(q)
            ? _allCustomers
            : _allCustomers.Where(c =>
                c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                c.PhoneNumber.Contains(q, StringComparison.OrdinalIgnoreCase));

        foreach (var item in query)
        {
            Customers.Add(item);
        }
    }

    private void LoadSelectedCustomerIntoForm()
    {
        if (SelectedCustomer == null)
        {
            ResetForm();
            return;
        }

        FormCustomerId = SelectedCustomer.Id;
        FormName = SelectedCustomer.Name;
        FormPhone = SelectedCustomer.PhoneNumber;
        FormPoints = SelectedCustomer.LoyaltyPoints.ToString();
        this.RaisePropertyChanged(nameof(IsEditing));
    }

    private void ResetForm()
    {
        FormCustomerId = 0;
        FormName = string.Empty;
        FormPhone = string.Empty;
        FormPoints = "0";
        SelectedCustomer = null;
        this.RaisePropertyChanged(nameof(IsEditing));
    }

    private void SaveCustomer()
    {
        if (string.IsNullOrWhiteSpace(FormName) || string.IsNullOrWhiteSpace(FormPhone))
        {
            StatusFeedback = "Customer name and phone number are required.";
            return;
        }

        if (!int.TryParse(FormPoints, out var points) || points < 0)
        {
            StatusFeedback = "Enter a valid positive integer for loyalty points.";
            return;
        }

        using var context = new PosDbContext();

        if (FormCustomerId == 0)
        {
            // Create
            var existing = context.Customers.FirstOrDefault(c => c.PhoneNumber == FormPhone.Trim() && c.IsActive);
            if (existing != null)
            {
                StatusFeedback = $"Phone number '{FormPhone.Trim()}' is already used by '{existing.Name}'.";
                return;
            }

            var newCustomer = new Customer
            {
                Name = FormName.Trim(),
                PhoneNumber = FormPhone.Trim(),
                LoyaltyPoints = points,
                IsActive = true
            };
            context.Customers.Add(newCustomer);
            context.SaveChanges();

            StatusFeedback = $"Registered new customer: {newCustomer.Name}";
        }
        else
        {
            // Update
            var customer = context.Customers.Find(FormCustomerId);
            if (customer == null)
            {
                StatusFeedback = "Customer not found.";
                return;
            }

            customer.Name = FormName.Trim();
            customer.PhoneNumber = FormPhone.Trim();
            customer.LoyaltyPoints = points;
            context.SaveChanges();

            StatusFeedback = $"Updated customer: {customer.Name}";
        }

        ResetForm();
        LoadCustomers();
    }

    private void DeleteSelectedCustomer()
    {
        if (FormCustomerId == 0) return;

        using var context = new PosDbContext();
        var customer = context.Customers.Find(FormCustomerId);
        if (customer != null)
        {
            customer.IsActive = false; // Soft delete
            context.SaveChanges();
            StatusFeedback = $"Customer '{customer.Name}' marked inactive (deleted).";
        }

        ResetForm();
        LoadCustomers();
    }

    private void AdjustPoints(bool isAdd)
    {
        if (SelectedCustomer == null)
        {
            StatusFeedback = "Select a customer from the directory first.";
            return;
        }

        if (!int.TryParse(PointsAdjustmentDelta, out var delta) || delta <= 0)
        {
            StatusFeedback = "Enter a positive points number to adjust.";
            return;
        }

        using var context = new PosDbContext();
        var customer = context.Customers.Find(SelectedCustomer.Id);
        if (customer == null) return;

        if (isAdd)
        {
            customer.LoyaltyPoints += delta;
        }
        else
        {
            customer.LoyaltyPoints = Math.Max(0, customer.LoyaltyPoints - delta);
        }

        context.SaveChanges();

        StatusFeedback = $"Adjusted points for '{customer.Name}'. Current balance: {customer.LoyaltyPoints} pts";
        LoadCustomers();
        LoadSelectedCustomerIntoForm();
    }
}
