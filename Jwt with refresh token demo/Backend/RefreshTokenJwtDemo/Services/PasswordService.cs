using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

namespace RefreshTokenJwtDemo.Services
{
    public class PasswordService
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100000;

        public string HashPassword(string password)
        {
            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            byte[] hash = KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: Iterations,
                numBytesRequested: HashSize
            );

            byte[] hashBytes = new byte[SaltSize + HashSize];
            Array.Copy(salt, 0, hashBytes, 0, SaltSize);
            Array.Copy(hash, 0, hashBytes, SaltSize, HashSize);

            return Convert.ToBase64String(hashBytes);
        }

        public bool VerifyPassword(string password, string hashedPassword)
        {
            try
            {
                byte[] hashBytes = Convert.FromBase64String(hashedPassword);
                byte[] salt = new byte[SaltSize];
                Array.Copy(hashBytes, 0, salt, 0, SaltSize);

                byte[] hash = KeyDerivation.Pbkdf2(
                    password: password,
                    salt: salt,
                    prf: KeyDerivationPrf.HMACSHA256,
                    iterationCount: Iterations,
                    numBytesRequested: HashSize
                );

                for (int i = 0; i < HashSize; i++)
                    if (hashBytes[i + SaltSize] != hash[i])
                        return false;

                return true;
            }
            catch { return false; }
        }

        public (bool IsValid, string? ErrorMessage) ValidatePasswordStrength(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return (false, "Password is required");
            if (password.Length < 8)
                return (false, "Password must be at least 8 characters");
            if (!password.Any(char.IsUpper))
                return (false, "Password must contain uppercase letter");
            if (!password.Any(char.IsLower))
                return (false, "Password must contain lowercase letter");
            if (!password.Any(char.IsDigit))
                return (false, "Password must contain number");
            if (!password.Any(ch => !char.IsLetterOrDigit(ch)))
                return (false, "Password must contain special character");

            return (true, null);
        }
    }
}
