namespace PiranhaCommerce.Ecommerce;

public enum ProductRelationKind
{
    /// <summary>"You may also like": shown on the product's own page.</summary>
    Related = 0,

    /// <summary>"Goes well with": shown with the product in the basket (a case for the phone).</summary>
    CrossSell = 1,
}
