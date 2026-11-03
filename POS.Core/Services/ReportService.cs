using System;
using System.IO;
using System.Linq;
using System.Text;
using POS.Core.Data;

namespace POS.Core.Services;

public class ShiftReportData
{
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string ReportType { get; set; } = "X-Report";
    public int TotalTransactions { get; set; }
    public int RefundedTransactions { get; set; }
    public decimal GrossSales { get; set; }
    public decimal TotalDiscounts { get; set; }
    public decimal TotalTax { get; set; }
    public decimal NetSales { get; set; }
    public decimal CashSales { get; set; }
    public decimal CardSales { get; set; }
    public decimal TotalRefundedAmount { get; set; }
}

public static class ReportService
{
    public static ShiftReportData GenerateShiftData(DateTime startDate, DateTime endDate, string reportType = "X-Report")
    {
        using var context = new PosDbContext();
        
        var allSales = context.Sales
            .Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate)
            .ToList();

        var activeSales = allSales.Where(s => !s.IsRefunded).ToList();
        var refundedSales = allSales.Where(s => s.IsRefunded).ToList();

        return new ShiftReportData
        {
            ReportType = reportType,
            GeneratedAt = DateTime.Now,
            TotalTransactions = activeSales.Count,
            RefundedTransactions = refundedSales.Count,
            TotalRefundedAmount = refundedSales.Sum(s => s.TotalAmount),
            GrossSales = activeSales.Sum(s => s.Subtotal),
            TotalDiscounts = activeSales.Sum(s => s.DiscountAmount),
            TotalTax = activeSales.Sum(s => s.TaxAmount),
            NetSales = activeSales.Sum(s => s.TotalAmount),
            CashSales = activeSales.Where(s => s.PaymentMethod == "Cash").Sum(s => s.TotalAmount),
            CardSales = activeSales.Where(s => s.PaymentMethod == "Card").Sum(s => s.TotalAmount)
        };
    }

    public static string FormatReport(ShiftReportData data, string managerName)
    {
        var sb = new StringBuilder();
        sb.AppendLine("========================================");
        sb.AppendLine($"           REGISTER {data.ReportType.ToUpper()}           ");
        sb.AppendLine("              RETAIL POS                ");
        sb.AppendLine("========================================");
        sb.AppendLine($"Generated:  {data.GeneratedAt:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Manager:    {managerName}");
        sb.AppendLine("----------------------------------------");
        sb.AppendLine($"Active Transactions:         {data.TotalTransactions,10}");
        sb.AppendLine($"Refunded Transactions:       {data.RefundedTransactions,10}");
        sb.AppendLine($"Refunded Volume:            -${data.TotalRefundedAmount,9:F2}");
        sb.AppendLine("----------------------------------------");
        sb.AppendLine($"Gross Sales:                 ${data.GrossSales,9:F2}");
        sb.AppendLine($"Total Discounts:            -${data.TotalDiscounts,9:F2}");
        sb.AppendLine($"Tax Collected:               ${data.TotalTax,9:F2}");
        sb.AppendLine($"NET SALES REVENUE:           ${data.NetSales,9:F2}");
        sb.AppendLine("----------------------------------------");
        sb.AppendLine("PAYMENT BREAKDOWN:");
        sb.AppendLine($"  Cash in Register:          ${data.CashSales,9:F2}");
        sb.AppendLine($"  Card Settlements:          ${data.CardSales,9:F2}");
        sb.AppendLine("========================================");
        if (data.ReportType == "Z-Report")
        {
            sb.AppendLine("  ** DRAWER BALANCED & SHIFT CLOSED **  ");
            sb.AppendLine("========================================");
        }

        var reportText = sb.ToString();

        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RetailPOS", "Reports");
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
