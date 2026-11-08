using System;
using System.Reactive;
using ReactiveUI;
using POS.Core.Models;

namespace POS.Desktop.ViewModels;

public class MainViewModel : ViewModelBase
{
    public User CurrentUser { get; }
    public bool IsManager => string.Equals(CurrentUser.Role, "Manager", StringComparison.OrdinalIgnoreCase);
    public string UserDisplayText => $"{CurrentUser.Username} ({CurrentUser.Role})";

    private ViewModelBase _currentView = null!;
    public ViewModelBase CurrentView
    {
        get => _currentView;
        set => this.RaiseAndSetIfChanged(ref _currentView, value);
    }

    private string _currentSectionTitle = "Dashboard";
    public string CurrentSectionTitle
    {
        get => _currentSectionTitle;
        set => this.RaiseAndSetIfChanged(ref _currentSectionTitle, value);
    }

    // Cached Sub-ViewModels
    public DashboardViewModel DashboardVM { get; }
    public PosTerminalViewModel PosTerminalVM { get; }
    public InventoryManagementViewModel InventoryVM { get; }
    public CustomerManagementViewModel CustomerVM { get; }
    public StaffManagementViewModel StaffVM { get; }
    public ShiftAuditViewModel ShiftAuditVM { get; }

    // Navigation Commands
    public ReactiveCommand<Unit, Unit> NavigateDashboardCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateTerminalCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateInventoryCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateCustomersCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateStaffCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateShiftAuditCommand { get; }

    public MainViewModel() : this(new User { Id = 1, Username = "admin", Role = "Manager" })
    {
    }

    public MainViewModel(User user)
    {
        CurrentUser = user;

        DashboardVM = new DashboardViewModel();
        PosTerminalVM = new PosTerminalViewModel(user);
        InventoryVM = new InventoryManagementViewModel();
        CustomerVM = new CustomerManagementViewModel();
        StaffVM = new StaffManagementViewModel();
        ShiftAuditVM = new ShiftAuditViewModel();

        // Default screen: Dashboard for Managers, Terminal for Cashiers
        if (IsManager)
        {
            CurrentView = DashboardVM;
            CurrentSectionTitle = "Business Intelligence & Dashboard";
        }
        else
        {
            CurrentView = PosTerminalVM;
            CurrentSectionTitle = "POS Cashier Register";
        }

        NavigateDashboardCommand = ReactiveCommand.Create(() =>
        {
            DashboardVM.RefreshData();
            CurrentView = DashboardVM;
            CurrentSectionTitle = "Business Intelligence & Dashboard";
        });

        NavigateTerminalCommand = ReactiveCommand.Create(() =>
        {
            PosTerminalVM.LoadProducts();
            CurrentView = PosTerminalVM;
            CurrentSectionTitle = "POS Cashier Register";
        });

        NavigateInventoryCommand = ReactiveCommand.Create(() =>
        {
            CurrentView = InventoryVM;
            CurrentSectionTitle = "Product & Inventory Management";
        });

        NavigateCustomersCommand = ReactiveCommand.Create(() =>
        {
            CurrentView = CustomerVM;
            CurrentSectionTitle = "Customer Loyalty & CRM";
        });

        NavigateStaffCommand = ReactiveCommand.Create(() =>
        {
            CurrentView = StaffVM;
            CurrentSectionTitle = "Staff & Access Control Management";
        });

        NavigateShiftAuditCommand = ReactiveCommand.Create(() =>
        {
            CurrentView = ShiftAuditVM;
            CurrentSectionTitle = "Shift Auditing & Financial Reports";
        });
    }
}
