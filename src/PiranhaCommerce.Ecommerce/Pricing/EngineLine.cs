namespace PiranhaCommerce.Ecommerce;

/// <summary>One basket line as the discount engine sees it: the unit price the buyer already has (after sales, group prices and quantity breaks).</summary>
internal sealed record EngineLine(Guid ProductId, int Quantity, decimal UnitPrice, decimal LineTotal);
