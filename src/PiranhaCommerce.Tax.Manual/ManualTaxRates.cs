using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Tax.Manual;

/// <summary>The pricing rules, kept apart from the database so they are easy to read and test.</summary>
public static class ManualTaxRates
{
    /// <summary>The class's rule for the country, else its fallback rule, else none (not taxed).</summary>
    public static TaxRule? RuleFor(IEnumerable<TaxRule> rules, Guid taxClassId, string countryCode)
    {
        var list = rules.Where(r => r.TaxClassId == taxClassId).ToList();
        return list.FirstOrDefault(r => string.Equals(r.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase))
               ?? list.FirstOrDefault(r => r.CountryCode == TaxRule.Fallback);
    }

    /// <summary>Each line, and shipping (at the default class's rate), rounded to the penny on its own.</summary>
    public static TaxResult Calculate(IReadOnlyList<TaxRule> rules, TaxRequest request)
    {
        TaxedAmount Apply(decimal net, Guid classId) =>
            RuleFor(rules, classId, request.CountryCode) is { } rule
                ? new TaxedAmount(Math.Round(net * rule.Rate / 100m, 2, MidpointRounding.AwayFromZero), rule.Name, rule.Rate)
                : new TaxedAmount(0m, null, 0m);
        return new TaxResult(request.Lines.Select(l => Apply(l.Amount, l.TaxClassId)).ToList(), Apply(request.ShippingAmount, request.DefaultTaxClassId));
    }
}
