using System;
using System.Linq;
using System.Security.Cryptography;
using POS.Core.Data;
using POS.Core.Models;

namespace POS.Core.Services;

public static class AuthService
{
    public static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        
        byte[] hashBytes = new byte[48];
        Array.Copy(salt, 0, hashBytes, 0, 16);
        Array.Copy(hash, 0, hashBytes, 16, 32);
        
        return Convert.ToBase64String(hashBytes);
    }

    public static bool IsValidHashFormat(string? storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash)) return false;
        try
        {
            byte[] hashBytes = Convert.FromBase64String(storedHash);
            return hashBytes.Length == 48;
        }
        catch
        {
            return false;
        }
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        try
        {
            byte[] hashBytes = Convert.FromBase64String(storedHash);
            if (hashBytes.Length != 48) return false;

            byte[] salt = new byte[16];
            Array.Copy(hashBytes, 0, salt, 0, 16);
            
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            
            for (int i = 0; i < 32; i++)
            {
                if (hashBytes[i + 16] != hash[i])
                    return false;
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static User? Authenticate(string username, string password)
    {
        using var context = new PosDbContext();
        context.EnsureSeedData();

        var user = context.Users.FirstOrDefault(u => u.Username == username);
        if (user == null) return null;

        if (VerifyPassword(password, user.PasswordHash))
        {
            return user;
        }
        return null;
    }
}
