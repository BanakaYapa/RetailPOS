using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using POS.Core.Data;
using POS.Core.Models;

namespace POS.ConsoleApp;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("--- Retail POS Transaction Test ---");

        using (var context = new PosDbContext())
        {
            // Ensure database is created
            context.Database.EnsureCreated();

            // 1. Ensure we have a test Cashier user
            var cashier = context.Users.FirstOrDefault(u => u.Username == "cashier1");
            if (cashier == null)
            {
                cashier = new User
                {
                    Username = "cashier1",
                    PasswordHash = "hashed_pass_123",
                    Role = "Cashier"
                };
                context.Users.Add(cashier);
                context.SaveChanges();
                Console.WriteLine($"Created test user: {cashier.Username}");
            }

            // 2. Ensure we have a product in stock
            var product = context.Products.FirstOrDefault(p => p.Barcode == "987654321");
            if (product == null)
            {
                product = new Product
                {
                    Name = "Wireless Barcode Scanner",
                    Barcode = "987654321",
                    Price = 75.00m,
                    StockQuantity = 10
                };
                context.Products.Add(product);
                context.SaveChanges();
                Console.WriteLine($"Added test product: {product.Name} (Stock: {product.StockQuantity})");
            }

            // 3. Simulate a Checkout Sale (Selling 2 items)
            int quantityToBuy = 2;
            if (product.StockQuantity >= quantityToBuy)
            {
                Console.WriteLine($"\nSimulating checkout: Buying {quantityToBuy}x '{product.Name}'...");

                // Create the Sale header
                var sale = new Sale
                {
                    SaleDate = DateTime.Now,
                    TotalAmount = product.Price * quantityToBuy,
                    PaymentMethod = "Cash",
                    UserId = cashier.Id
                };

                // Create the Sale line item
                var saleItem = new SaleItem
                {
                    ProductId = product.Id,
                    Quantity = quantityToBuy,
                    UnitPrice = product.Price
                };

                sale.SaleItems.Add(saleItem);

                // Deduct inventory atomically
                product.StockQuantity -= quantityToBuy;

                // Save sale and updated stock to SQLite database
                context.Sales.Add(sale);
                context.SaveChanges();

                Console.WriteLine($"Sale successfully completed! Sale ID: {sale.Id} | Total: ${sale.TotalAmount}");
                Console.WriteLine($"Updated stock for '{product.Name}': {product.StockQuantity} remaining.");
            }
            else
            {
                Console.WriteLine("Error: Not enough stock available for this transaction!");
            }

            // 4. Print summary of all sales in database
            var totalSales = context.Sales
                .Include(s => s.SaleItems)
                .ThenInclude(si => si.Product)
                .Include(s => s.User)
                .ToList();

            Console.WriteLine($"\nTotal Recorded Sales in Database: {totalSales.Count}");
            foreach (var s in totalSales)
            {
                Console.WriteLine($"- Sale #{s.Id} | Date: {s.SaleDate:g} | Total: ${s.TotalAmount} | Cashier: {s.User?.Username}");
                foreach (var item in s.SaleItems)
                {
                    Console.WriteLine($"    * {item.Quantity}x {item.Product?.Name} @ ${item.UnitPrice} each");
                }
            }
        }
        
        Console.WriteLine("\nTest run completed successfully!");
    }
}