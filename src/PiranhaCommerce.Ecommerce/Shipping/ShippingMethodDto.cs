using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

/// <param name="ProviderTitle">Null when the provider is not installed: the method is then never offered.</param>
/// <param name="SettingsPath">The admin page where its prices are set, when the provider has one.</param>
public sealed record ShippingMethodDto(Guid Id, string Name, string Provider, decimal? FreeOver, bool Active, int Position, string? ProviderTitle = null, string? SettingsPath = null)
{
    public IReadOnlyList<string> Countries { get; init; } = [];
    public IReadOnlyList<Guid> ZoneIds { get; init; } = [];
    public int? MinWeightGrams { get; init; }
    public int? MaxWeightGrams { get; init; }
    public decimal? MinGoodsValue { get; init; }
    public decimal? MaxGoodsValue { get; init; }
    public Guid? CustomerGroupId { get; init; }
    public IReadOnlyList<DiscountTargetDto> ExcludedProducts { get; init; } = [];
    public IReadOnlyList<DiscountTargetDto> ExcludedCategories { get; init; } = [];
    public string? OptionGroup { get; init; }

    /// <summary>Everything needed to save the method again unchanged, for changing one thing.</summary>
    public ShippingMethodInput ToInput() => new()
    {
        Name = Name, Provider = Provider, FreeOver = FreeOver, Active = Active, Position = Position, Countries = Countries.ToList(), ZoneIds = ZoneIds.ToList(),
        MinWeightGrams = MinWeightGrams, MaxWeightGrams = MaxWeightGrams, MinGoodsValue = MinGoodsValue, MaxGoodsValue = MaxGoodsValue,
        CustomerGroupId = CustomerGroupId, ExcludedProductIds = ExcludedProducts.Select(p => p.Id).ToList(),
        ExcludedCategoryIds = ExcludedCategories.Select(c => c.Id).ToList(), OptionGroup = OptionGroup,
    };
}
