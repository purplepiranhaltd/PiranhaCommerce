using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

[Audited]
public class DiscountRuleCategory
{
    public Guid RuleId { get; set; }
    public Guid CategoryId { get; set; }
}
