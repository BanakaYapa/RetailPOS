using System;
using System.Collections.Generic;
using System.Linq;
using POS.Core.Models;

namespace POS.Desktop.ViewModels;

public class HeldOrder
{
    public int HoldId { get; set; }
    public DateTime HeldAt { get; set; }
    public List<CartItem> Items { get; set; } = new();
    public Customer? Customer { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal TotalPreview { get; set; }

    public string Summary => $"#{HoldId} ({HeldAt:HH:mm}) • {(Customer?.Name ?? "Walk-in")} • {Items.Sum(i => i.Quantity)} items (LKR {TotalPreview:N2})";
}
