using System.Security.Cryptography;
using System.Text;

namespace VitalCheck.Web.Data
{
    /// <summary>
    /// Provides SHA-256 password hashing consistent with VitalCheckDB credentials.
    /// </summary>
    public static class PasswordHasher
    {
        public static string HashPassword(string plainPassword)
        {
            if (string.IsNullOrEmpty(plainPassword)) return string.Empty;

            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainPassword));
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
            {
                sb.Append(b.ToString("x2"));
            }
            return sb.ToString();
        }

        public static bool VerifyPassword(string plainPassword, string storedHash)
        {
            if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrEmpty(storedHash))
                return false;

            string computed = HashPassword(plainPassword);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed),
                Encoding.UTF8.GetBytes(storedHash));
        }
    }
}
