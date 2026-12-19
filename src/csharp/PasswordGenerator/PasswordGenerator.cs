using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace SecurePasswords;

/// <summary>
/// Educational secure password generator using OS cryptographic randomness,
/// single-byte rejection sampling, and Fisher-Yates shuffling.
/// </summary>
public static class PasswordGenerator
{
    private const string Numbers = "0123456789";
    private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    private const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string DefaultSymbols = "!@#$%^&*()-_=+[]{}|;:,.<>?/~`";

    /// <summary>
    /// Returns a cryptographically secure, uniformly distributed index in [0, max).
    /// </summary>
    public static int GetUnbiasedIndex(int max)
    {
        if (max < 1 || max > 256)
        {
            throw new ArgumentOutOfRangeException(
                nameof(max),
                max,
                "The maximum must be between 1 and 256."
            );
        }

        int limit = (256 / max) * max;
        Span<byte> buffer = stackalloc byte[1];
        int value;

        do
        {
            RandomNumberGenerator.Fill(buffer);
            value = buffer[0];
        } while (value >= limit);

        return value % max;
    }

    /// <summary>
    /// Shuffles an array in place using Fisher-Yates with cryptographically secure index selection.
    /// </summary>
    public static void SecureShuffle<T>(T[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        SecureShuffle(items.AsSpan());
    }

    /// <summary>
    /// Shuffles a span in place using Fisher-Yates with cryptographically secure index selection.
    /// </summary>
    public static void SecureShuffle<T>(Span<T> items)
    {
        if (items.Length > 256)
        {
            throw new ArgumentOutOfRangeException(
                nameof(items),
                items.Length,
                "Cannot shuffle more than 256 items with single-byte sampling."
            );
        }

        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = GetUnbiasedIndex(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    /// <summary>
    /// Generates a password satisfying the requested length and mandatory character categories.
    /// </summary>
    public static string GenerateSecurePassword(
        int length = 16,
        bool useNumbers = true,
        bool useLowercase = true,
        bool useUppercase = true,
        bool useSymbols = true,
        bool useSpaces = false,
        string? customSymbols = null
    )
    {
        if (length < 8 || length > 256)
        {
            throw new ArgumentOutOfRangeException(
                nameof(length),
                length,
                "Password length must be between 8 and 256."
            );
        }

        List<string> categories = new(5);

        if (useNumbers)
        {
            categories.Add(Numbers);
        }

        if (useLowercase)
        {
            categories.Add(Lowercase);
        }

        if (useUppercase)
        {
            categories.Add(Uppercase);
        }

        if (useSymbols)
        {
            string symbols = !string.IsNullOrEmpty(customSymbols)
                ? customSymbols
                : DefaultSymbols;

            foreach (char c in symbols)
            {
                if (c is < '\x21' or > '\x7E')
                {
                    throw new ArgumentException(
                        "Only printable ASCII symbols without spaces are supported.",
                        nameof(customSymbols)
                    );
                }
            }

            categories.Add(Deduplicate(symbols));
        }

        if (useSpaces)
        {
            categories.Add(" ");
        }

        if (categories.Count == 0)
        {
            throw new ArgumentException(
                "At least one character category must be enabled."
            );
        }

        char[] pool = BuildUniquePool(categories);
        Span<char> password = stackalloc char[length];

        try
        {
            int index = 0;

            foreach (string category in categories)
            {
                password[index++] = category[GetUnbiasedIndex(category.Length)];
            }

            while (index < length)
            {
                password[index++] = pool[GetUnbiasedIndex(pool.Length)];
            }

            SecureShuffle(password);

            return new string(password);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(password));
        }
    }

    private static string Deduplicate(string input)
    {
        HashSet<char> seen = new();
        List<char> unique = new(Math.Min(input.Length, 95));
        AppendUniqueChars(input, seen, unique);
        return new string(CollectionsMarshal.AsSpan(unique));
    }

    private static char[] BuildUniquePool(List<string> categories)
    {
        HashSet<char> seen = new();
        List<char> unique = new(95);

        foreach (string category in categories)
        {
            AppendUniqueChars(category, seen, unique);
        }

        return unique.ToArray();
    }

    private static void AppendUniqueChars(string source, HashSet<char> seen, List<char> target)
    {
        foreach (char c in source)
        {
            if (seen.Add(c))
            {
                target.Add(c);
            }
        }
    }
}
