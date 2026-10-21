using System;
using System.Linq;
using POS.Core.Data;
using POS.Core.Models;

namespace POS.ConsoleApp;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("--- Initializing Retail POS Database ---");

        using (var context = new PosDbContext())
        {
            // Ensure the database and tables are created
            context.Database.EnsureCreated();
            Console.WriteLine("SQLite Database initialized successfully!");

            // Check if our product already exists to avoid duplicate entries on re-runs
            if (!context.Products.Any(p => p.Barcode == "123456789"))
            {
                var testProduct = new Product
                {
                    Name = "Sample Barcode Scanner",
                    Barcode = "123456789",
                    Price = 45.99m,
                    StockQuantity = 15
                };

                context.Products.Add(testProduct);
                context.SaveChanges();
                Console.WriteLine("Added sample product to database.");
            }

            // Query and display all products in the database
            var products = context.Products.ToList();
            Console.WriteLine($"\nCurrent Products in Database ({products.Count}):");
            foreach (var p in products)
            {
                Console.WriteLine($"- [{p.Barcode}] {p.Name} | Price: ${p.Price} | Stock: {p.StockQuantity}");
            }
        }
        
        Console.WriteLine("\nTest completed successfully!");
    }
}