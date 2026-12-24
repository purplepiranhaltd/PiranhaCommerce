namespace PiranhaCommerce.Customers;

/// <summary>
/// How a package that keeps personal data about customers (orders, loyalty, reviews...) takes part in export and erasure. Register one
/// with <c>services.AddSingleton&lt;ICustomerDataContributor, T&gt;()</c>. Customers itself owns the customer record, address book and login.
/// </summary>
public interface ICustomerDataContributor
{
    /// <summary>A short stable name for this package's part of an export and of the erasure record, e.g. "orders".</summary>
    string Name { get; }

    /// <summary>
    /// Reasons erasure must be refused for now (an order still open, a refund still owed). Empty when it can go ahead. Never put personal
    /// data in a reason: it is shown to staff and returned by the API. Runs inside the erasure transaction, so the answer cannot go stale.
    /// </summary>
    Task<IReadOnlyList<string>> CheckErasureAsync(CustomerSubject subject, CancellationToken ct = default);

    /// <summary>Everything held about the person, as plain data that serialises to JSON. Null when there is none.</summary>
    Task<object?> ExportAsync(CustomerSubject subject, CancellationToken ct = default);

    /// <summary>
    /// Erases or anonymises the person's data. Runs INSIDE the transaction the erasure service opened on the same context: do not open
    /// your own, and do not save outside it. Records that must be kept (for accounts) are anonymised, not deleted. Returns how many
    /// records changed.
    /// </summary>
    Task<int> EraseAsync(CustomerSubject subject, CancellationToken ct = default);
}
