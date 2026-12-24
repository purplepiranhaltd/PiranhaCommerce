namespace PiranhaCommerce.Ecommerce;

/// <summary>The priority rule's choice, held until staff confirm it or move it.</summary>
public sealed class StaffDecideAllocationRule : IOrderAllocationRule
{
    public const string RuleKey = "staff";
    private readonly PriorityAllocationRule _priority = new();

    public string Key => RuleKey;
    public string Title => "Staff decide";
    public string Description => "Stock is set aside by priority order when the order is placed, so it cannot be sold twice. Staff then confirm where it is sent from, or move it, before anything can be sent.";
    public bool NeedsConfirmation => true;

    public Task<IReadOnlyList<AllocationShare>?> AllocateAsync(AllocationRequest request, CancellationToken ct = default) => _priority.AllocateAsync(request, ct);
}
