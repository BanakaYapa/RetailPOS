namespace POS.Core.Models;

public class SaleItem
{
    public int Id { get; set; }
    
    public int SaleId { get; set; }
    public Sale? Sale { get; set; }
    
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; } // Stored at the time of sale (protects against future price changes)
    
    public decimal SubTotal => Quantity * UnitPrice;
}