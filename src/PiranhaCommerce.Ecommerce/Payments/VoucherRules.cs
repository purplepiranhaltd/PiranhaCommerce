using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

public static class VoucherRules
{
    /// <summary>One answer for every kind of failure, so a guessed code reveals nothing.</summary>
    public const string NotValid = "That voucher is not valid.";

    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // 32 symbols, no 0/O/1/I
    private const int CodeLength = 16; // 16 x 5 bits = 80 bits

    /// <summary>XXXX-XXXX-XXXX-XXXX from a cryptographic random source.</summary>
    public static string NewCode()
    {
        var chars = new char[CodeLength];
        for (var i = 0; i < chars.Length; i++) chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        var s = new string(chars);
        return $"{s[..4]}-{s[4..8]}-{s[8..12]}-{s[12..]}";
    }

    public static string Normalize(string code) => new(code.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    public static string Hash(string code) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(code))));

    /// <summary>Why the voucher cannot be spent right now, or null when it can.</summary>
    public static string? Problem(GiftVoucher? v, string currency, DateTimeOffset now)
    {
        if (v is null || !v.Active || v.Balance <= 0) return NotValid;
        if (v.ExpiresUtc is { } end && end <= now) return NotValid;
        if (!string.Equals(v.Currency, currency, StringComparison.OrdinalIgnoreCase)) return NotValid;
        return null;
    }
}
