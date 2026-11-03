using System;

namespace POS.Core.Models;

public class StockLog
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int QuantityChanged { get; set; } // Positive for restock/return, negative for damage/shrinkage
    public string Reason { get; set; } = string.Empty; // "Restock", "Damage", "Refund", "Initial"
    public string AdjustedBy { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
}
