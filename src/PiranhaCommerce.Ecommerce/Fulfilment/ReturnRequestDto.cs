namespace PiranhaCommerce.Ecommerce;

public sealed record ReturnRequestDto(
    Guid Id, Guid OrderId, string OrderReference, ReturnRequestStatus Status, string Reason, string? Note, string? ResponseNote,
    DateTimeOffset RequestedUtc, DateTimeOffset? RespondedUtc, string? RespondedBy, Guid? ReceivedReturnId, IReadOnlyList<ReturnRequestLineDto> Lines)
{
    /// <summary>What a buyer sees: not which staff member answered.</summary>
    public ReturnRequestDto ForShopper() => this with { RespondedBy = null };
}
