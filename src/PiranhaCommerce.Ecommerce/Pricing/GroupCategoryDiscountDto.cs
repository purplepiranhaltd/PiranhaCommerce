namespace PiranhaCommerce.Ecommerce;

public sealed record GroupCategoryDiscountDto(Guid CategoryId, string CategoryName, Guid? ParentId, decimal Percent);
