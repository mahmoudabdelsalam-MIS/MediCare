using System.Security.Cryptography;

namespace MediCare.BLL.Helpers
{
    /// <summary>
    /// فئة مساعدة لتشفير والتحقق من كلمات المرور باستخدام خوارزمية PBKDF2 المعتمدة أمنياً في .NET
    /// مع دعم التوافق التراجعي لكلمات المرور التجريبية السابقة.
    /// </summary>
    public static class PasswordHasher
    {
        private const int SaltSize = 16; // 128-bit salt
        private const int KeySize = 32;  // 256-bit subkey
        private const int Iterations = 100_000;
        private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

        public static string HashPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("كلمة المرور لا يمكن أن تكون فارغة.", nameof(password));

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                Algorithm,
                KeySize);

            return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPassword(string password, string storedHash)
        {
            if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(password))
                return false;

            // دعم التوافق التراجعي: في حال وجود مستخدمين مسجلين مسبقاً بنص صريح (Plain Text)
            if (string.Equals(storedHash, password, StringComparison.Ordinal))
                return true;

            var parts = storedHash.Split('.');
            if (parts.Length != 2)
                return false;

            try
            {
                byte[] salt = Convert.FromBase64String(parts[0]);
                byte[] hash = Convert.FromBase64String(parts[1]);

                byte[] testHash = Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    Iterations,
                    Algorithm,
                    KeySize);

                return CryptographicOperations.FixedTimeEquals(hash, testHash);
            }
            catch
            {
                return false;
            }
        }
    }
}
