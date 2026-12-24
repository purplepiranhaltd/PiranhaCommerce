using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Customers;

internal sealed partial class CustomerAccountService : ICustomerExternalAccess
{
    public async Task<ExistingCustomer?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalized = Normalize(email);
        var found = await (from c in db.Set<Customer>().AsNoTracking()
                           where c.NormalizedEmail == normalized
                           select new { c.Id, Login = db.Set<CustomerLogin>().Where(l => l.CustomerId == c.Id).Select(l => new { l.EmailVerifiedUtc }).FirstOrDefault() })
            .FirstOrDefaultAsync(ct);
        return found is null ? null : new ExistingCustomer(found.Id, found.Login is not null, found.Login?.EmailVerifiedUtc is not null);
    }

    public async Task<ProfileDto> CreateAsync(string email, string? firstName, string? lastName, bool emailVerified, CancellationToken ct = default)
    {
        var normalized = Normalize(email);
        if (await db.Set<Customer>().AnyAsync(c => c.NormalizedEmail == normalized, ct)) throw Taken();
        var customer = new Customer { Email = email.Trim(), NormalizedEmail = normalized, FirstName = Clean(firstName), LastName = Clean(lastName) };
        var now = DateTimeOffset.UtcNow;
        db.Add(customer);
        db.Add(NewPlaceholderLogin(customer.Id, now, emailVerified));
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw Taken();
        }
        return ToProfile(customer);
    }

    public async Task AdoptAsync(Guid customerId, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var login = await db.Set<CustomerLogin>().FirstOrDefaultAsync(l => l.CustomerId == customerId, ct);
        var detail = login is null ? "no sign-in before" : login.EmailVerifiedUtc is null ? "unverified password wiped" : "already verified";
        if (login is null)
        {
            db.Add(NewPlaceholderLogin(customerId, now, verified: true));
        }
        else if (login.EmailVerifiedUtc is null)
        {
            // Whoever registered this address first never proved it, so their password is not trusted: replace it and end every session it opened.
            login.PasswordHash = Hasher.HashPassword(Dummy, Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
            login.PasswordChangedUtc = now;
            login.SessionVersion++;
            login.EmailVerifiedUtc = now;
        }
        await db.SaveChangesAsync(ct);
        await RecordAsync(customerId, "social-adopted", null, detail, ct);
    }

    public async Task<SignInResult> SignInAsync(Guid customerId, string? code, CancellationToken ct = default)
    {
        var row = await (from l in db.Set<CustomerLogin>().AsNoTracking()
                         join c in db.Set<Customer>().AsNoTracking() on l.CustomerId equals c.Id
                         where l.CustomerId == customerId
                         select new { c.Email, c.Active, l.LockoutEnd, l.SessionVersion, l.EmailVerifiedUtc }).FirstOrDefaultAsync(ct);
        if (row is null || !row.Active) return new(SignInStatus.Invalid, null, null);
        if (row.LockoutEnd is { } until && until > DateTimeOffset.UtcNow) return new(SignInStatus.LockedOut, null, null);
        if (options.Value.RequireVerifiedEmail && row.EmailVerifiedUtc is null) return new(SignInStatus.Unverified, null, null);
        return await SecondStepAsync(new SignInResult(SignInStatus.Valid, customerId, row.Email, row.SessionVersion), code, ct);
    }

    public async Task RecordAsync(Guid customerId, string action, string? detail, CancellationToken ct = default)
        => await RecordAsync(customerId, action, actor: null, detail, ct);

    public async Task RecordByStaffAsync(Guid customerId, string action, string? actor, string? detail, CancellationToken ct = default)
        => await RecordAsync(customerId, action, actor, detail, ct);

    private CustomerLogin NewPlaceholderLogin(Guid customerId, DateTimeOffset now, bool verified) => new()
    {
        CustomerId = customerId,
        PasswordHash = Hasher.HashPassword(Dummy, Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32))), // nobody knows it
        CreatedUtc = now,
        PasswordChangedUtc = now,
        EmailVerifiedUtc = verified ? now : null,
    };
}
