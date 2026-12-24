using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Customers;

internal sealed partial class CustomerAccountService : ICustomerTwoFactorService
{
    private const string SetupPurpose = "TwoFactorSetup";
    private const string ChallengePurpose = "TwoFactorChallenge";
    private const int ChallengeMinutes = 5;
    private const int SetupTokenMinutes = 10;
    private const int RecoveryCodeCount = 10;
    // No 0/O or 1/I/L, so a code read off paper is not misread.
    private const string RecoveryAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    /// <summary>What a shopper typed, as the stored form: no spaces or dashes, upper case.</summary>
    private static string CleanCode(string? code)
        => string.Concat((code ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-')).ToUpperInvariant();

    private static bool LooksLikeAppCode(string clean) => clean.Length == 6 && clean.All(char.IsAsciiDigit);

    public async Task<TwoFactorStatusDto?> GetStatusAsync(Guid customerId, CancellationToken ct = default)
    {
        if (!await db.Set<Customer>().AnyAsync(c => c.Id == customerId, ct)) return null;
        var enabled = await db.Set<CustomerTwoFactor>().AsNoTracking().Where(t => t.CustomerId == customerId && t.EnabledUtc != null)
            .Select(t => t.EnabledUtc).FirstOrDefaultAsync(ct);
        var left = enabled is null ? 0 : await db.Set<CustomerRecoveryCode>().CountAsync(r => r.CustomerId == customerId && r.UsedUtc == null, ct);
        return new TwoFactorStatusDto(enabled is not null, enabled, left, options.Value.RequireTwoFactor);
    }

    public async Task<TwoFactorSetupDto?> BeginSetupAsync(Guid customerId, CancellationToken ct = default)
    {
        var customer = await (from c in db.Set<Customer>().AsNoTracking()
                              join l in db.Set<CustomerLogin>().AsNoTracking() on c.Id equals l.CustomerId
                              where c.Id == customerId && c.Active
                              select c.Email).FirstOrDefaultAsync(ct);
        if (customer is null) return null;

        var existing = await db.Set<CustomerTwoFactor>().FirstOrDefaultAsync(t => t.CustomerId == customerId, ct);
        if (existing?.EnabledUtc is not null)
            throw new PiranhaCommerceValidationException("TwoFactor", "Two-factor sign-in is already on. Turn it off first to set it up again.");

        // An unfinished key made in the last half hour is kept, so reloading the page does not change a QR code already scanned.
        var now = DateTimeOffset.UtcNow;
        var secret = existing is not null && existing.CreatedUtc > now.AddMinutes(-30) ? existing.SecretKey : Totp.NewSecret();
        if (existing is null) db.Add(new CustomerTwoFactor { CustomerId = customerId, SecretKey = secret, CreatedUtc = now });
        else if (existing.SecretKey != secret) { existing.SecretKey = secret; existing.CreatedUtc = now; }
        await db.SaveChangesAsync(ct);

        var issuer = Uri.EscapeDataString(options.Value.TwoFactorIssuer);
        var uri = $"otpauth://totp/{issuer}:{Uri.EscapeDataString(customer)}?secret={secret}&issuer={issuer}&algorithm=SHA1&digits=6&period={Totp.Period}";
        return new TwoFactorSetupDto(string.Join(' ', Enumerable.Range(0, (secret.Length + 3) / 4).Select(i => secret.Substring(i * 4, Math.Min(4, secret.Length - i * 4)))), uri);
    }

    public async Task<IReadOnlyList<string>?> EnableAsync(Guid customerId, string code, CancellationToken ct = default)
    {
        var row = await db.Set<CustomerTwoFactor>().FirstOrDefaultAsync(t => t.CustomerId == customerId && t.EnabledUtc == null, ct);
        var clean = CleanCode(code);
        if (row is null || !LooksLikeAppCode(clean) || Totp.Match(row.SecretKey, clean, DateTimeOffset.UtcNow) is not { } step) return null;

        row.EnabledUtc = DateTimeOffset.UtcNow;
        row.LastUsedStep = step; // the code just typed cannot be used again to sign in
        var codes = await ReplaceRecoveryCodesAsync(customerId, ct);
        return codes;
    }

    /// <summary>Makes a fresh set, stores their hashes in place of any older ones, and returns the codes (the only time they are readable). Saves.</summary>
    private async Task<IReadOnlyList<string>> ReplaceRecoveryCodesAsync(Guid customerId, CancellationToken ct)
    {
        var old = await db.Set<CustomerRecoveryCode>().Where(r => r.CustomerId == customerId).ToListAsync(ct);
        db.RemoveRange(old);
        var codes = new List<string>(RecoveryCodeCount);
        for (var i = 0; i < RecoveryCodeCount; i++)
        {
            var raw = new string(RandomNumberGenerator.GetItems<char>(RecoveryAlphabet, 10));
            codes.Add($"{raw[..5]}-{raw[5..]}");
            db.Add(new CustomerRecoveryCode { Id = Guid.NewGuid(), CustomerId = customerId, CodeHash = Hash(raw) });
        }
        await db.SaveChangesAsync(ct);
        return codes;
    }

    /// <summary>True when the code is a current authenticator code (each works once) or an unused recovery code (which it uses up).</summary>
    private async Task<bool> VerifyCodeAsync(Guid customerId, string? code, CancellationToken ct)
    {
        var clean = CleanCode(code);
        if (clean.Length == 0) return false;
        var key = await db.Set<CustomerTwoFactor>().AsNoTracking().Where(t => t.CustomerId == customerId && t.EnabledUtc != null)
            .Select(t => new { t.SecretKey, t.LastUsedStep }).FirstOrDefaultAsync(ct);
        if (key is null) return false;

        if (LooksLikeAppCode(clean))
        {
            if (Totp.Match(key.SecretKey, clean, DateTimeOffset.UtcNow) is not { } step || step <= key.LastUsedStep) return false;
            // One atomic statement, so two requests with the same code cannot both win.
            return await db.Set<CustomerTwoFactor>().Where(t => t.CustomerId == customerId && t.LastUsedStep < step)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.LastUsedStep, step), ct) > 0;
        }

        var hash = Hash(clean);
        var now = DateTimeOffset.UtcNow;
        return await db.Set<CustomerRecoveryCode>().Where(r => r.CustomerId == customerId && r.CodeHash == hash && r.UsedUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.UsedUtc, (DateTimeOffset?)now), ct) > 0;
    }

    public async Task<bool> DisableAsync(Guid customerId, string password, string code, CancellationToken ct = default)
    {
        var email = await db.Set<Customer>().Where(c => c.Id == customerId && c.Active).Select(c => c.Email).FirstOrDefaultAsync(ct);
        if (email is null) return false;

        // The password is checked, and counted, as at sign-in; a wrong code counts too, so a stolen token cannot be used to guess either.
        var check = await CheckAsync(email, password, resetFailures: false, ct);
        if (check.Status != SignInStatus.Valid || check.CustomerId != customerId) return false;
        if (!await VerifyCodeAsync(customerId, code, ct))
        {
            await RecordFailureAsync(customerId, ct);
            return false;
        }
        await ClearFailuresAsync(customerId, ct);

        await db.Set<CustomerRecoveryCode>().Where(r => r.CustomerId == customerId).ExecuteDeleteAsync(ct);
        return await db.Set<CustomerTwoFactor>().Where(t => t.CustomerId == customerId).ExecuteDeleteAsync(ct) > 0;
    }

    public async Task<IReadOnlyList<string>?> RegenerateRecoveryCodesAsync(Guid customerId, string code, CancellationToken ct = default)
    {
        if (!await VerifyCodeAsync(customerId, code, ct))
        {
            await RecordFailureAsync(customerId, ct);
            return null;
        }
        return await ReplaceRecoveryCodesAsync(customerId, ct);
    }

    /// <summary>A single-use value that lets someone who has just proved their password set up two-factor, when the shop requires it. Not a sign-in.</summary>
    private Task<string> CreateSetupTokenAsync(Guid customerId, CancellationToken ct) => CreateTokenAsync(customerId, SetupPurpose, SetupTokenMinutes, ct);

    private async Task<string> CreateTokenAsync(Guid customerId, string purpose, int minutes, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        await db.Set<CustomerToken>().Where(t => t.CustomerId == customerId && t.Purpose == purpose && t.UsedUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedUtc, (DateTimeOffset?)now), ct); // only the newest one works
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var token = new CustomerToken { Id = Guid.NewGuid(), CustomerId = customerId, Purpose = purpose, TokenHash = Hash(secret), CreatedUtc = now, ExpiresUtc = now.AddMinutes(minutes) };
        db.Add(token);
        await db.SaveChangesAsync(ct);
        return $"{token.Id:N}.{secret}";
    }

    public Task<Guid?> CheckSetupTokenAsync(string setupToken, CancellationToken ct = default) => CheckTokenAsync(setupToken, SetupPurpose, ct);

    private async Task<Guid?> CheckTokenAsync(string token, string purpose, CancellationToken ct)
    {
        var parts = (token ?? "").Split('.', 2);
        if (parts.Length != 2 || !Guid.TryParseExact(parts[0], "N", out var tokenId)) return null;
        var row = await db.Set<CustomerToken>().AsNoTracking().Where(t => t.Id == tokenId && t.Purpose == purpose)
            .Select(t => new { t.CustomerId, t.TokenHash, t.UsedUtc, t.ExpiresUtc }).FirstOrDefaultAsync(ct);
        if (row is null || row.UsedUtc is not null || row.ExpiresUtc <= DateTimeOffset.UtcNow) return null;
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(row.TokenHash), Encoding.ASCII.GetBytes(Hash(parts[1])))) return null;
        return await db.Set<Customer>().AnyAsync(c => c.Id == row.CustomerId && c.Active, ct) ? row.CustomerId : null;
    }

    public async Task<bool> CheckChallengeAsync(string challenge, CancellationToken ct = default) => await CheckTokenAsync(challenge, ChallengePurpose, ct) is not null;

    public async Task<SignInResult> CompleteChallengeAsync(string challenge, string code, CancellationToken ct = default)
    {
        if (await CheckTokenAsync(challenge, ChallengePurpose, ct) is not { } customerId) return new(SignInStatus.Invalid, null, null);
        var result = await ((ICustomerExternalAccess)this).SignInAsync(customerId, code, ct); // active, not locked out, then the code (a wrong one counts toward the lockout)
        if (result.Status != SignInStatus.Valid) return result.Status == SignInStatus.TwoFactorRequired ? new(SignInStatus.Invalid, null, null) : result;
        var tokenId = Guid.ParseExact(challenge.Split('.', 2)[0], "N");
        var now = DateTimeOffset.UtcNow;
        var spent = await db.Set<CustomerToken>().Where(t => t.Id == tokenId && t.Purpose == ChallengePurpose && t.UsedUtc == null && t.ExpiresUtc > now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedUtc, (DateTimeOffset?)now), ct) > 0;
        return spent ? result : new(SignInStatus.Invalid, null, null); // two requests with the same challenge and code: one wins
    }

    public async Task<SignInResult?> CompleteSetupSignInAsync(string setupToken, CancellationToken ct = default)
    {
        if (await CheckSetupTokenAsync(setupToken, ct) is not { } customerId) return null; // wrong, used or expired
        var tokenId = Guid.ParseExact(setupToken.Split('.', 2)[0], "N");
        var now = DateTimeOffset.UtcNow;
        var spent = await db.Set<CustomerToken>().Where(t => t.Id == tokenId && t.Purpose == SetupPurpose && t.UsedUtc == null && t.ExpiresUtc > now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedUtc, (DateTimeOffset?)now), ct) > 0;
        if (!spent) return null;
        var row = await (from l in db.Set<CustomerLogin>().AsNoTracking()
                         join c in db.Set<Customer>().AsNoTracking() on l.CustomerId equals c.Id
                         where l.CustomerId == customerId && c.Active
                         select new { c.Email, l.SessionVersion }).FirstOrDefaultAsync(ct);
        if (row is null) return null;
        await ClearFailuresAsync(customerId, ct);
        return new SignInResult(SignInStatus.Valid, customerId, row.Email, row.SessionVersion);
    }

    private Task ClearFailuresAsync(Guid customerId, CancellationToken ct)
        => db.Set<CustomerLogin>().Where(l => l.CustomerId == customerId).ExecuteUpdateAsync(s => s.SetProperty(l => l.AccessFailedCount, 0), ct);
}
