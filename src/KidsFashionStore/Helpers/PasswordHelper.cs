using System;
using System.Security.Cryptography;
using System.Text;

namespace KidsFashionStore.Helpers
{
    public static class PasswordHelper
    {
        public static string Sha256(string input)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? ""));
                return BitConverter.ToString(bytes).Replace("-", ""); // hex CHỮ HOA
            }
        }
    }
}
