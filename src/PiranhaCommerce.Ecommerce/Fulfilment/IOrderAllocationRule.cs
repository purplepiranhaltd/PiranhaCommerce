using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Decides which locations supply an order. Register more with <c>services.AddSingleton&lt;IOrderAllocationRule, T&gt;()</c>; the shop chooses
/// one by <see cref="Key"/> under Orders, then Online supply. What a rule returns is checked: it must give each line exactly its quantity,
/// from the sources offered and within what they have.
/// </summary>
public interface IOrderAllocationRule
{
    string Key { get; }
    string Title { get; }
    string Description { get; }

    /// <summary>True when what the rule chooses is only a proposal: nothing is sent until staff have confirmed or changed it.</summary>
    bool NeedsConfirmation => false;

    /// <summary>
    /// Called before the order is placed, outside the database transaction, for a rule that has to ask somewhere else (a map or postcode
    /// service) before it can choose. What it returns comes back as <see cref="AllocationRequest.Prepared"/>. It must not fail the order:
    /// return null when there is nothing to offer. Only the chosen rule is asked.
    /// </summary>
    Task<object?> PrepareAsync(AddressInput shipTo, IReadOnlyList<AllocationSource> sources, CancellationToken ct = default) => Task.FromResult<object?>(null);

    /// <summary>Null when the order cannot be supplied.</summary>
    Task<IReadOnlyList<AllocationShare>?> AllocateAsync(AllocationRequest request, CancellationToken ct = default);
}
