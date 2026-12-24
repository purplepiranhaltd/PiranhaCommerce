using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

[Audited]
public class ProductOptionValue : Entity
{
    public Guid OptionId { get; set; }
    public required string Value { get; set; }
    public int Position { get; set; }
}
