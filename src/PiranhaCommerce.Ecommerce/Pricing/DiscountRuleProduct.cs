using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

[Audited]
public class DiscountRuleProduct
{
    public Guid RuleId { get; set; }
    public Guid ProductId { get; set; }
}
