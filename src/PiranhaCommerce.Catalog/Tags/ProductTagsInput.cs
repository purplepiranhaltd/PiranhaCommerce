namespace PiranhaCommerce.Catalog;

/// <summary>Replaces the whole set of tags a product has.</summary>
public sealed class ProductTagsInput
{
    /// <summary>Tag names, in any letter case. One that does not exist yet is made. At most 50, each up to 50 characters.</summary>
    public List<string> Tags { get; set; } = [];
}
