using System;
using System.Collections.Generic;
using System.Linq;
using POS.Core.Data;

namespace POS.Core.Services;

public class DashboardSummary
{
    public decimal TodayRevenue { get; set; }
    public int TodayTransactions { get; set; }
    public int TotalCustomers { get; set; }
    public int LowStockItemsCount { get; set; }
    public List<DailySalesPoint> Last7DaysSales { get; set; } = new();
}

public class DailySalesPoint
{
    public string DayLabel { get; set; } = string.Empty;
    public decimal TotalSales { get; set; }
    public double BarHeightNormalized { get; set; } // 0 - 150px for native Avalonia visual bars
}

public static class AnalyticsService
{
    public static DashboardSummary GetDashboardData()
    {
        using var context = new PosDbContext();
        var today = DateTime.Today;
        var endOfToday = today.AddDays(1).AddTicks(-1);

        var todaySales = context.Sales
            .Where(s => s.SaleDate >= today && s.SaleDate <= endOfToday && !s.IsRefunded)
            .ToList();

        var summary = new DashboardSummary
        {
            TodayRevenue = todaySales.Sum(s => s.TotalAmount),
            TodayTransactions = todaySales.Count,
            TotalCustomers = context.Customers.Count(c => c.IsActive),
            LowStockItemsCount = context.Products.Count(p => p.IsActive && p.StockQuantity <= 5)
        };

        // Last 7 days breakdown for visual chart
        var sevenDaysAgo = today.AddDays(-6);
        var recentSales = context.Sales
            .Where(s => s.SaleDate >= sevenDaysAgo && !s.IsRefunded)
            .ToList();

        var points = new List<DailySalesPoint>();
        decimal maxDailySales = 100m; // base scale floor

        for (int i = 6; i >= 0; i--)
        {
            var date = today.AddDays(-i);
            var totalForDay = recentSales
                .Where(s => s.SaleDate.Date == date)
                .Sum(s => s.TotalAmount);

            if (totalForDay > maxDailySales)
                maxDailySales = totalForDay;

            points.Add(new DailySalesPoint
            {
                DayLabel = date.ToString("ddd (MM/dd)"),
                TotalSales = totalForDay
            });
        }

        foreach (var p in points)
        {
            p.BarHeightNormalized = (double)(p.TotalSales / maxDailySales) * 140.0 + 8.0;
        }

        summary.Last7DaysSales = points;
        return summary;
    }
}
