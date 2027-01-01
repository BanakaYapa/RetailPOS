using System;
using System.Reactive;
using ReactiveUI;
using POS.Core.Models;
using POS.Desktop.Services;

namespace POS.Desktop.ViewModels;

public class MainViewModel : ViewModelBase
{
    public User CurrentUser { get; }
    public bool IsManager => string.Equals(CurrentUser.Role, "Manager", StringComparison.OrdinalIgnoreCase);
    public string UserDisplayText => CurrentUser.Username;
    public string UserRoleText => CurrentUser.Role.ToUpperInvariant();

    private ViewModelBase _currentView = null!;
    public ViewModelBase CurrentView
    {
        get => _currentView;
        set => this.RaiseAndSetIfChanged(ref _currentView, value);
    }

    private string _currentSectionTitle = "Analytics Hub";
    public string CurrentSectionTitle
    {
        get => _currentSectionTitle;
        set => this.RaiseAndSetIfChanged(ref _currentSectionTitle, value);
    }

    private string _currentSectionSubtitle = "Real-time store performance & revenue telemetry";
    public string CurrentSectionSubtitle
    {
        get => _currentSectionSubtitle;
        set => this.RaiseAndSetIfChanged(ref _currentSectionSubtitle, value);
    }

    private string _activeNav = "Dashboard";
    public string ActiveNav
    {
        get => _activeNav;
        set
        {
            this.RaiseAndSetIfChanged(ref _activeNav, value);
            this.RaisePropertyChanged(nameof(IsDashboardActive));
            this.RaisePropertyChanged(nameof(IsTerminalActive));
            this.RaisePropertyChanged(nameof(IsSalesHistoryActive));
            this.RaisePropertyChanged(nameof(IsInventoryActive));
            this.RaisePropertyChanged(nameof(IsCustomersActive));
            this.RaisePropertyChanged(nameof(IsStaffActive));
            this.RaisePropertyChanged(nameof(IsAuditActive));
        }
    }

    public bool IsDashboardActive => ActiveNav == "Dashboard";
    public bool IsTerminalActive => ActiveNav == "Terminal";
    public bool IsSalesHistoryActive => ActiveNav == "SalesHistory";
    public bool IsInventoryActive => ActiveNav == "Inventory";
    public bool IsCustomersActive => ActiveNav == "Customers";
    public bool IsStaffActive => ActiveNav == "Staff";
    public bool IsAuditActive => ActiveNav == "Audit";

    public DashboardViewModel DashboardVM { get; }
    public PosTerminalViewModel PosTerminalVM { get; }
    public SalesHistoryViewModel SalesHistoryVM { get; }
    public InventoryManagementViewModel InventoryVM { get; }
    public CustomerManagementViewModel CustomerVM { get; }
    public StaffManagementViewModel StaffVM { get; }
    public ShiftAuditViewModel ShiftAuditVM { get; }

    public ReactiveCommand<Unit, Unit> NavigateDashboardCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateTerminalCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateSalesHistoryCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateInventoryCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateCustomersCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateStaffCommand { get; }
    public ReactiveCommand<Unit, Unit> NavigateShiftAuditCommand { get; }

    public MainViewModel() : this(new User { Id = 1, Username = "admin", Role = "Manager" })
    {
    }

    private bool _isSidebarOpen = true;
    public bool IsSidebarOpen
    {
        get => _isSidebarOpen;
        set => this.RaiseAndSetIfChanged(ref _isSidebarOpen, value);
    }

    public bool IsSystemTheme => ThemeService.CurrentMode == AppThemeMode.System;
    public bool IsLightTheme => ThemeService.CurrentMode == AppThemeMode.Light;
    public bool IsDarkTheme => ThemeService.CurrentMode == AppThemeMode.Dark;

    public ReactiveCommand<Unit, Unit> ToggleSidebarCommand { get; }
    public ReactiveCommand<string, Unit> SetThemeCommand { get; }
    public ReactiveCommand<Unit, Unit> LogoutCommand { get; }

    public MainViewModel(User user, Action? onLogout = null)
    {
        CurrentUser = user;
        ToggleSidebarCommand = ReactiveCommand.Create(() => { IsSidebarOpen = !IsSidebarOpen; });
        SetThemeCommand = ReactiveCommand.Create<string>(modeName =>
        {
            if (Enum.TryParse<AppThemeMode>(modeName, ignoreCase: true, out var mode))
            {
                ThemeService.SetTheme(mode);
            }
        });
        ThemeService.ModeChanged += _ =>
        {
            this.RaisePropertyChanged(nameof(IsSystemTheme));
            this.RaisePropertyChanged(nameof(IsLightTheme));
            this.RaisePropertyChanged(nameof(IsDarkTheme));
        };
        LogoutCommand = ReactiveCommand.Create(() => { onLogout?.Invoke(); });

        DashboardVM = new DashboardViewModel();
        PosTerminalVM = new PosTerminalViewModel(user);
        SalesHistoryVM = new SalesHistoryViewModel(user);
        InventoryVM = new InventoryManagementViewModel();
        CustomerVM = new CustomerManagementViewModel();
        StaffVM = new StaffManagementViewModel();
        ShiftAuditVM = new ShiftAuditViewModel();

        if (IsManager)
        {
            ActiveNav = "Dashboard";
            CurrentView = DashboardVM;
            CurrentSectionTitle = "Analytics Hub";
            CurrentSectionSubtitle = "Real-time store performance & revenue telemetry";
        }
        else
        {
            ActiveNav = "Terminal";
            CurrentView = PosTerminalVM;
            CurrentSectionTitle = "Register Terminal #01";
            CurrentSectionSubtitle = "Fast barcode checkout, loyalty & split tender";
        }

        NavigateDashboardCommand = ReactiveCommand.Create(() =>
        {
            DashboardVM.RefreshData();
            ActiveNav = "Dashboard";
            CurrentView = DashboardVM;
            CurrentSectionTitle = "Analytics Hub";
            CurrentSectionSubtitle = "Real-time store performance & revenue telemetry";
        });

        NavigateTerminalCommand = ReactiveCommand.Create(() =>
        {
            PosTerminalVM.LoadProducts();
            ActiveNav = "Terminal";
            CurrentView = PosTerminalVM;
            CurrentSectionTitle = "Register Terminal #01";
            CurrentSectionSubtitle = "Fast barcode checkout, loyalty & split tender";
        });

        NavigateSalesHistoryCommand = ReactiveCommand.Create(() =>
        {
            SalesHistoryVM.LoadSales();
            ActiveNav = "SalesHistory";
            CurrentView = SalesHistoryVM;
            CurrentSectionTitle = "Sales History & Receipts";
            CurrentSectionSubtitle = "Lookup past transactions, reprint receipts & process refunds";
        });

        NavigateInventoryCommand = ReactiveCommand.Create(() =>
        {
            InventoryVM.LoadProducts();
            ActiveNav = "Inventory";
            CurrentView = InventoryVM;
            CurrentSectionTitle = "Stock & Inventory Catalog";
            CurrentSectionSubtitle = "SKU management, pricing & shrinkage audit logs";
        });

        NavigateCustomersCommand = ReactiveCommand.Create(() =>
        {
            CustomerVM.LoadCustomers();
            ActiveNav = "Customers";
            CurrentView = CustomerVM;
            CurrentSectionTitle = "Loyalty & Customer CRM";
            CurrentSectionSubtitle = "Member directory, tiers & points ledger";
        });

        NavigateStaffCommand = ReactiveCommand.Create(() =>
        {
            StaffVM.LoadStaff();
            ActiveNav = "Staff";
            CurrentView = StaffVM;
            CurrentSectionTitle = "Operator Access Control";
            CurrentSectionSubtitle = "Role permissions & PBKDF2 credential management";
        });

        NavigateShiftAuditCommand = ReactiveCommand.Create(() =>
        {
            ActiveNav = "Audit";
            CurrentView = ShiftAuditVM;
            CurrentSectionTitle = "Shift Audits & Reconciliation";
            CurrentSectionSubtitle = "X/Z register closures, CSV exports & refunds";
        });
    }
}
