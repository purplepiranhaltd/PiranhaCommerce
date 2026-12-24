namespace PiranhaCommerce.Ecommerce;

public sealed class PostcodeLookupOptions
{
    public const string SectionName = "PiranhaCommerce:Ecommerce:PostcodeLookup";

    /// <summary>The postcodes.io service, which is free and open source. Point it at your own copy to keep postcodes inside your network.</summary>
    public string BaseUrl { get; set; } = "https://api.postcodes.io";

    /// <summary>Longest to wait for an answer. A slow service must not slow checkout down: the order is then sent by priority order.</summary>
    public int TimeoutSeconds { get; set; } = 3;
}
