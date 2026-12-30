using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using InstaLike.Core.SharedKernel;

namespace InstaLike.Core.Accounts
{
    /// <summary>
    /// Represents a password stored as a Base64-encoded salted hash and supports
    /// verification of plain-text passwords.
    /// </summary>
    /// <remarks>
    /// Passwords created through this type must contain at least six characters.
    /// The string representation hides the hash, so that it does not end up in logs or messages.
    /// </remarks>
    public sealed partial class Password : ValueObject<string>
    {
        internal const byte MinimumPasswordLength = 6;
        private const byte SaltSize = 16;
        private const byte HashSize = 32;
        private const int HashIterations = 600000;
        private const int RegexTimeoutMilliseconds = 1000;

        private Password() : base(string.Empty) { }

        private Password(string base64String) : base(base64String) { }

        private Password(byte[] hash) : base(Convert.ToBase64String(hash)) { }

        /// <summary>
        /// Creates a password from a plain text string.
        /// </summary>
        /// <param name="password">The password.</param>
        public static Result<Password> Create(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                return Result.Failure<Password>(AccountErrors.PasswordEmpty);
            }

            if (password.Length < MinimumPasswordLength)
            {
                return Result.Failure<Password>(AccountErrors.PasswordTooShort);
            }

            return Result.Ok(new Password(HashPassword(password)));
        }

        public bool HashMatches(string password)
        {
            var storedHashedPassword = Convert.FromBase64String(Value);
            var saltPart = storedHashedPassword.AsSpan(0, SaltSize).ToArray();
            var hashedPassword = saltPart.Concat(DeriveHash(password, saltPart)).ToArray();
            return CryptographicOperations.FixedTimeEquals(hashedPassword, storedHashedPassword);
        }

        public static explicit operator Password(string base64Password)
        {
            if (!IsBase64String(base64Password))
            {
                throw new InvalidCastException("The specified password is not a valid base64 string");
            }

            return new Password(base64Password);
        }

        public static explicit operator Password(byte[] hashBytes)
        {
            return new Password(hashBytes);
        }

        public override string ToString() => "***";

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = DeriveHash(password, salt);
            byte[] hashBytes = new byte[SaltSize + HashSize];
            Array.Copy(salt, 0, hashBytes, 0, SaltSize);
            Array.Copy(hash, 0, hashBytes, SaltSize, HashSize);
            return Convert.ToBase64String(hashBytes);
        }

        private static byte[] DeriveHash(string password, byte[] salt)
        {
            return Rfc2898DeriveBytes.Pbkdf2(password, salt, HashIterations, HashAlgorithmName.SHA256, HashSize);
        }

        private static bool IsBase64String(string s)
        {
            return !string.IsNullOrEmpty(s)
                && s.Length != 0
                && s.Length % 4 == 0
                && Base64Format().IsMatch(s);
        }

        [GeneratedRegex(@"^[a-zA-Z0-9\+/]*={0,2}$", RegexOptions.None, RegexTimeoutMilliseconds)]
        private static partial Regex Base64Format();
    }
}
