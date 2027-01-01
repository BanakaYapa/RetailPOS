using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using POS.Core.Data;
using POS.Core.Models;

namespace POS.Core.Services;

public static class SaleService
{
    /// <summary>
    /// Marks a sale as refunded, restores item stock quantities, and records StockLog audit entries.
    /// </summary>
    public static (bool Success, string Message) RefundSale(int saleId, string adjustedBy = "Manager")
    {
        using var context = new PosDbContext();
        var sale = context.Sales
            .Include(s => s.SaleItems)
            .FirstOrDefault(s => s.Id == saleId);

        if (sale == null)
        {
            return (false, $"Sale #{saleId} not found.");
        }

        if (sale.IsRefunded)
        {
            return (false, $"Sale #{saleId} has already been refunded.");
        }

        sale.IsRefunded = true;

        foreach (var item in sale.SaleItems)
        {
            var prod = context.Products.Find(item.ProductId);
            if (prod != null)
            {
                prod.StockQuantity += item.Quantity;
                context.StockLogs.Add(new StockLog
                {
                    ProductId = prod.Id,
                    QuantityChanged = item.Quantity,
                    Reason = $"Customer Refund Sale #{sale.Id}",
                    AdjustedBy = adjustedBy,
                    Timestamp = DateTime.Now
                });
            }
        }

        context.SaveChanges();
        return (true, $"Successfully refunded Sale #{sale.Id} (LKR {sale.TotalAmount:N2}) and restored items to stock.");
    }
}
