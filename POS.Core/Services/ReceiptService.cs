using System;
using System.IO;
using System.Text;
using POS.Core.Models;

namespace POS.Core.Services;

public static class ReceiptService
{
    public static string GenerateReceipt(Sale sale, string cashierName, Customer? customer = null, bool saveToDisk = true)
    {
        var sb = new StringBuilder();
        sb.AppendLine("==========================================");
        sb.AppendLine("                RETAIL POS                ");
        sb.AppendLine("             Store Terminal #1            ");
        sb.AppendLine("==========================================");
        sb.AppendLine($"Receipt #: {sale.Id.ToString().PadLeft(6, '0')}");
        sb.AppendLine($"Date:      {sale.SaleDate:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Cashier:   {cashierName}");
        if (customer != null)
        {
            sb.AppendLine($"Customer:  {customer.Name} ({customer.PhoneNumber})");
        }
        sb.AppendLine("------------------------------------------");
        sb.AppendLine("Item                Qty    Price     Total");
        sb.AppendLine("------------------------------------------");

        foreach (var item in sale.SaleItems)
        {
            var name = item.Product != null ? item.Product.Name : $"Item #{item.ProductId}";
            if (name.Length > 17) name = name.Substring(0, 14) + "...";
            var lineTotal = item.Quantity * item.UnitPrice;
            sb.AppendLine($"{name.PadRight(17)} {item.Quantity.ToString().PadLeft(3)} {item.UnitPrice,8:N2} {lineTotal,9:N2}");
        }

        sb.AppendLine("------------------------------------------");
        sb.AppendLine($"Subtotal:                  LKR {sale.Subtotal,10:N2}");
        if (sale.DiscountAmount > 0)
        {
            sb.AppendLine($"Discount:                 -LKR {sale.DiscountAmount,10:N2}");
        }
        sb.AppendLine($"Tax (8%):                  LKR {sale.TaxAmount,10:N2}");
        sb.AppendLine($"TOTAL:                     LKR {sale.TotalAmount,10:N2}");
        sb.AppendLine("------------------------------------------");
        sb.AppendLine($"Payment Method:            {sale.PaymentMethod}");
        if (sale.PaymentMethod == "Cash")
        {
            sb.AppendLine($"Tendered:                  LKR {sale.AmountTendered,10:N2}");
            sb.AppendLine($"Change:                    LKR {sale.ChangeDue,10:N2}");
        }
        if (customer != null)
        {
            sb.AppendLine("------------------------------------------");
            sb.AppendLine($"Points Redeemed:           {sale.PointsRedeemed,14}");
            sb.AppendLine($"Points Earned:            +{sale.PointsEarned,13}");
            sb.AppendLine($"Updated Points Balance:    {customer.LoyaltyPoints,14}");
        }
        sb.AppendLine("==========================================");
        sb.AppendLine("        Thank you for your business!      ");
        sb.AppendLine("==========================================");

        var receiptText = sb.ToString();

        if (saveToDisk)
        {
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
        }

        return receiptText;
    }
}
