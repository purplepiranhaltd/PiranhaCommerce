namespace PiranhaCommerce.Site;

/// <summary>One price band: the domains from <see cref="From"/> to <see cref="To"/> (null for no upper limit) each cost <see cref="Price"/>.</summary>
public sealed record PriceBand(int From, int? To, decimal Price, string Description);
