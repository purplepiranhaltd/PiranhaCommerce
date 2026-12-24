namespace PiranhaCommerce.Catalog;

/// <summary>Lets another package say a location is in use, so that it keeps holding stock and stays active.</summary>
public interface IStockLocationGuard
{
    /// <summary>Why the location must stay as it is, in words for the person changing it, or null when it may change.</summary>
    Task<string?> WhyNeededAsync(Guid locationId, CancellationToken ct = default);
}
