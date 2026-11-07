using System;
using System.Collections.Generic;

namespace POS.Core.Models;

public class Sale
{
    public int Id { get; set; }
    public DateTime SaleDate { get; set; } = DateTime.UtcNow;
    
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    
    public string PaymentMethod { get; set; } = "Cash"; // "Cash" or "Card"
    public decimal AmountTendered { get; set; }
    public decimal ChangeDue { get; set; }
    public bool IsRefunded { get; set; } = false;

    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int PointsEarned { get; set; }
    public int PointsRedeemed { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public List<SaleItem> SaleItems { get; set; } = new();
}
