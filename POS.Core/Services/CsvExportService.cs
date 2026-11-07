using System;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.EntityFrameworkCore;
using POS.Core.Data;

namespace POS.Core.Services;

public static class CsvExportService
{
    public static string ExportSalesAndInventory()
    {
        using var context = new PosDbContext();
        var exportDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RetailPOS",
            "Exports"
        );
        Directory.CreateDirectory(exportDir);

        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var salesFile = Path.Combine(exportDir, $"Sales_{timestamp}.csv");
        var inventoryFile = Path.Combine(exportDir, $"Inventory_{timestamp}.csv");

        // 1. Export Sales
        var salesSb = new StringBuilder();
        salesSb.AppendLine("SaleId,Date,Cashier,CustomerPhone,PaymentMethod,Subtotal,Discount,Tax,Total,Status");

        var sales = context.Sales
            .Include(s => s.User)
            .Include(s => s.Customer)
            .OrderByDescending(s => s.SaleDate)
            .ToList();

        foreach (var s in sales)
        {
            var status = s.IsRefunded ? "Refunded" : "Completed";
            var phone = s.Customer?.PhoneNumber ?? "Walk-in";
            var cashier = s.User?.Username ?? "Unknown";
            salesSb.AppendLine($"{s.Id},{s.SaleDate:yyyy-MM-dd HH:mm:ss},{cashier},{phone},{s.PaymentMethod},{s.Subtotal:F2},{s.DiscountAmount:F2},{s.TaxAmount:F2},{s.TotalAmount:F2},{status}");
        }
        File.WriteAllText(salesFile, salesSb.ToString());

        // 2. Export Inventory
        var invSb = new StringBuilder();
        invSb.AppendLine("ProductId,Barcode,Name,UnitPrice,StockQuantity,StockValue");

        var products = context.Products.OrderBy(p => p.Id).ToList();
        foreach (var p in products)
        {
            var cleanName = p.Name.Replace(",", " ");
            var stockVal = p.Price * p.StockQuantity;
            invSb.AppendLine($"{p.Id},{p.Barcode},{cleanName},{p.Price:F2},{p.StockQuantity},{stockVal:F2}");
        }
        File.WriteAllText(inventoryFile, invSb.ToString());

        return exportDir;
    }
}
