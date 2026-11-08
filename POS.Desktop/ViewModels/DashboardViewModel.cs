using System.Collections.ObjectModel;
using ReactiveUI;
using POS.Core.Services;

namespace POS.Desktop.ViewModels;

public class DashboardViewModel : ViewModelBase
{
    private decimal _todayRevenue;
    public decimal TodayRevenue
    {
        get => _todayRevenue;
        set => this.RaiseAndSetIfChanged(ref _todayRevenue, value);
    }

    private int _todayTransactions;
    public int TodayTransactions
    {
        get => _todayTransactions;
        set => this.RaiseAndSetIfChanged(ref _todayTransactions, value);
    }

    private int _totalCustomers;
    public int TotalCustomers
    {
        get => _totalCustomers;
        set => this.RaiseAndSetIfChanged(ref _totalCustomers, value);
    }

    private int _lowStockCount;
    public int LowStockCount
    {
        get => _lowStockCount;
        set => this.RaiseAndSetIfChanged(ref _lowStockCount, value);
    }

    public ObservableCollection<DailySalesPoint> SalesChartPoints { get; } = new();

    public DashboardViewModel()
    {
        RefreshData();
    }

    public void RefreshData()
    {
        var data = AnalyticsService.GetDashboardData();
        TodayRevenue = data.TodayRevenue;
        TodayTransactions = data.TodayTransactions;
        TotalCustomers = data.TotalCustomers;
        LowStockCount = data.LowStockItemsCount;

        SalesChartPoints.Clear();
        foreach (var point in data.Last7DaysSales)
        {
            SalesChartPoints.Add(point);
        }
    }
}
