using System;
using System.IO;
using System.Linq;
using System.Text;
using POS.Core.Data;

namespace POS.Core.Services;

public class ShiftReportData
{
    public string ReportType { get; set; } = "X-Report";
    public DateTime GeneratedAt { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public int TotalTransactions { get; set; }
    public decimal GrossSales { get; set; }
    public decimal TotalDiscounts { get; set; }
    public decimal TotalTax { get; set; }
    public decimal NetRevenue { get; set; }
    public decimal CashTotal { get; set; }
    public decimal CardTotal { get; set; }
    public decimal AverageBasket { get; set; }
}

public static class ReportService
{
    public static ShiftReportData GenerateShiftData(DateTime start, DateTime end, string reportType = "X-Report")
    {
        using var context = new PosDbContext();
        var sales = context.Sales
            .Where(s => s.SaleDate >= start && s.SaleDate <= end && !s.IsRefunded)
            .ToList();

        var totalTx = sales.Count;
        var netRev = sales.Sum(s => s.TotalAmount);
        var totalDisc = sales.Sum(s => s.DiscountAmount);
        var totalTax = sales.Sum(s => s.TaxAmount);
        var gross = sales.Sum(s => s.Subtotal);

        var cashTotal = sales.Where(s => s.PaymentMethod == "Cash").Sum(s => s.TotalAmount);
        var cardTotal = sales.Where(s => s.PaymentMethod == "Card").Sum(s => s.TotalAmount);

        return new ShiftReportData
        {
            ReportType = reportType,
            GeneratedAt = DateTime.Now,
            PeriodStart = start,
            PeriodEnd = end,
            TotalTransactions = totalTx,
            GrossSales = gross,
            TotalDiscounts = totalDisc,
            TotalTax = totalTax,
            NetRevenue = netRev,
            CashTotal = cashTotal,
            CardTotal = cardTotal,
            AverageBasket = totalTx > 0 ? netRev / totalTx : 0m
        };
    }

    public static string FormatReport(ShiftReportData data, string managerName)
    {
        var sb = new StringBuilder();
        sb.AppendLine("==============================================");
        sb.AppendLine($"         RETAIL POS - {data.ReportType.ToUpper()}         ");
        sb.AppendLine("==============================================");
        sb.AppendLine($"Generated:   {data.GeneratedAt:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Manager:     {managerName}");
        sb.AppendLine($"Period:      {data.PeriodStart:yyyy-MM-dd HH:mm} to {data.PeriodEnd:HH:mm}");
        sb.AppendLine("----------------------------------------------");
        sb.AppendLine($"Completed Sales Count:   {data.TotalTransactions,18}");
        sb.AppendLine($"Average Ticket Size:     LKR {data.AverageBasket,14:N2}");
        sb.AppendLine("----------------------------------------------");
        sb.AppendLine($"Gross Sales (Subtotal):  LKR {data.GrossSales,14:N2}");
        sb.AppendLine($"Total Discounts:        -LKR {data.TotalDiscounts,14:N2}");
        sb.AppendLine($"Total Tax Collected:     LKR {data.TotalTax,14:N2}");
        sb.AppendLine($"NET REVENUE:             LKR {data.NetRevenue,14:N2}");
        sb.AppendLine("----------------------------------------------");
        sb.AppendLine("TENDER BREAKDOWN");
        sb.AppendLine($"Cash Drawer Total:       LKR {data.CashTotal,14:N2}");
        sb.AppendLine($"Card Terminal Total:     LKR {data.CardTotal,14:N2}");
        sb.AppendLine("==============================================");
        if (data.ReportType == "Z-Report")
        {
            sb.AppendLine("   *** END-OF-DAY SHIFT CLOSED & ARCHIVED *** ");
            sb.AppendLine("==============================================");
        }

        var reportText = sb.ToString();

        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RetailPOS", "ShiftReports");
            Directory.CreateDirectory(folder);
            var filePath = Path.Combine(folder, $"{data.ReportType}_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
            File.WriteAllText(filePath, reportText);
        }
        catch
        {
        }

        return reportText;
    }
}
