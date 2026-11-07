using System;
using System.IO;
using System.Text;
using POS.Core.Models;

namespace POS.Core.Services;

public static class ReceiptService
{
    public static string GenerateReceipt(Sale sale, string cashierName, Customer? customer = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("========================================");
        sb.AppendLine("              RETAIL POS                ");
        sb.AppendLine("           Store Terminal #1            ");
        sb.AppendLine("========================================");
        sb.AppendLine($"Receipt #: {sale.Id.ToString().PadLeft(6, '0')}");
        sb.AppendLine($"Date:      {sale.SaleDate:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Cashier:   {cashierName}");
        if (customer != null)
        {
            sb.AppendLine($"Customer:  {customer.Name} ({customer.PhoneNumber})");
        }
        sb.AppendLine("----------------------------------------");
        sb.AppendLine("Item                  Qty  Price   Total");
        sb.AppendLine("----------------------------------------");

        foreach (var item in sale.SaleItems)
        {
            var name = item.Product != null ? item.Product.Name : $"Item #{item.ProductId}";
            if (name.Length > 18) name = name.Substring(0, 15) + "...";
            var lineTotal = item.Quantity * item.UnitPrice;
            sb.AppendLine($"{name.PadRight(18)} {item.Quantity.ToString().PadLeft(3)} {item.UnitPrice,6:F2} {lineTotal,7:F2}");
        }

        sb.AppendLine("----------------------------------------");
        sb.AppendLine($"Subtotal:                    ${sale.Subtotal,8:F2}");
        if (sale.DiscountAmount > 0)
        {
            sb.AppendLine($"Discount:                   -${sale.DiscountAmount,8:F2}");
        }
        sb.AppendLine($"Tax (8%):                    ${sale.TaxAmount,8:F2}");
        sb.AppendLine($"TOTAL:                       ${sale.TotalAmount,8:F2}");
        sb.AppendLine("----------------------------------------");
        sb.AppendLine($"Payment Method:              {sale.PaymentMethod}");
        if (sale.PaymentMethod == "Cash")
        {
            sb.AppendLine($"Tendered:                    ${sale.AmountTendered,8:F2}");
            sb.AppendLine($"Change:                      ${sale.ChangeDue,8:F2}");
        }
        if (customer != null)
        {
            sb.AppendLine("----------------------------------------");
            sb.AppendLine($"Points Redeemed:             {sale.PointsRedeemed,9}");
            sb.AppendLine($"Points Earned:              +{sale.PointsEarned,8}");
            sb.AppendLine($"Updated Points Balance:      {customer.LoyaltyPoints,9}");
        }
        sb.AppendLine("========================================");
        sb.AppendLine("       Thank you for your business!     ");
        sb.AppendLine("========================================");

        var receiptText = sb.ToString();

        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RetailPOS", "Receipts");
            Directory.CreateDirectory(folder);
            var filePath = Path.Combine(folder, $"Receipt_{sale.Id}_{DateTime.Now:yyyyMMddHHmmss}.txt");
            File.WriteAllText(filePath, receiptText);
        }
        catch
        {
        }

        return receiptText;
    }
}
