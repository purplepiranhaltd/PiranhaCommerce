namespace PiranhaCommerce.Ecommerce;

/// <param name="AwaitingDecision">Nothing can be sent until staff have confirmed or changed where it comes from.</param>
/// <param name="CanDecide">The person asking fulfils orders for every location involved, which moving stock between them needs.</param>
public sealed record AllocationChoicesDto(bool AwaitingDecision, IReadOnlyList<AllocationChoiceLineDto> Lines, bool CanDecide = true);
