using System;
using System.IO;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Core.Data;

public class PosDbContext : DbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<StockLog> StockLogs => Set<StockLog>();
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        var appDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), 
            "RetailPOS"
        );
        Directory.CreateDirectory(appDataFolder);
        
        var dbPath = Path.Combine(appDataFolder, "pos.db");
        optionsBuilder.UseSqlite($"Data Source={dbPath}");
    }

    public void EnsureSeedData()
    {
        Database.EnsureCreated();
        EnsureProductCategoryColumn();

        EnsureUser("admin", "admin123", "Manager");
        EnsureUser("cashier1", "cashier123", "Cashier");

        if (!Customers.Any())
        {
            Customers.Add(new Customer
            {
                Name = "Walk-in VIP",
                PhoneNumber = "0771234567",
                LoyaltyPoints = 250
            });
        }

        SaveChanges();
    }

    private void EnsureProductCategoryColumn()
    {
        var conn = Database.GetDbConnection();
        var shouldClose = conn.State != System.Data.ConnectionState.Open;
        if (shouldClose) conn.Open();

        try
        {
            using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = "PRAGMA table_info(Products);";
            var hasCategory = false;
            using (var reader = checkCmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (string.Equals(reader["name"]?.ToString(), "Category", StringComparison.OrdinalIgnoreCase))
                    {
                        hasCategory = true;
                        break;
                    }
                }
            }

            if (!hasCategory)
            {
                using var alterCmd = conn.CreateCommand();
                alterCmd.CommandText = "ALTER TABLE Products ADD COLUMN Category TEXT NOT NULL DEFAULT 'General';";
                alterCmd.ExecuteNonQuery();
            }
        }
        finally
        {
            if (shouldClose) conn.Close();
        }
    }

    private void EnsureUser(string username, string defaultPassword, string role)
    {
        var user = Users.FirstOrDefault(u => u.Username == username);
        if (user == null)
        {
            Users.Add(new User
            {
                Username = username,
                PasswordHash = AuthService.HashPassword(defaultPassword),
                Role = role
            });
        }
        else if (!AuthService.IsValidHashFormat(user.PasswordHash))
        {
            user.PasswordHash = AuthService.HashPassword(defaultPassword);
            user.Role = role;
        }
    }
}
