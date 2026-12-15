using System;
using System.Security.Cryptography;
using System.Text;

namespace WebAPI_CoffeeShop.Utilities
{
    /// <summary>Shop status values stored in Supplier.isActive.</summary>
    public static class SupplierStatus
    {
        public const int Pending = 0;
        public const int Active = 1;
        public const int Suspended = 2;
        public const int Rejected = 3;
    }

    /// <summary>One-time password link tokens for shop accounts (table dbo.SupplierPasswordToken, migration 0001).</summary>
    public static class SupplierPasswordTokens
    {
        public const string Setup = "setup";
        public const string Reset = "reset";
        public const int MinPasswordLength = 8;

        public static bool IsPurpose(string purpose) => purpose == Setup || purpose == Reset;

        /// <summary>Reset links live 1 hour; first-password links after approval live 7 days.</summary>
        public static TimeSpan Lifetime(string purpose) => purpose == Setup ? TimeSpan.FromDays(7) : TimeSpan.FromHours(1);

        /// <summary>32 random bytes, URL-safe base64.</summary>
        public static string NewToken()
        {
            byte[] bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>SHA-256 hex; only this is stored.</summary>
        public static string Hash(string token)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(token ?? string.Empty));
                var sb = new StringBuilder(64);
                foreach (byte b in hash)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static bool IsStrongEnough(string password) =>
            !string.IsNullOrEmpty(password) && password.Length >= MinPasswordLength && password.Length <= 100;
    }
}
