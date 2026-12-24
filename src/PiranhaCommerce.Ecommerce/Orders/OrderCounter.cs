namespace PiranhaCommerce.Ecommerce;

/// <summary>Single-row counter behind order numbers; incremented inside the checkout transaction, whose row lock serialises checkouts.</summary>
public class OrderCounter
{
    public int Id { get; set; } = 1;
    public long LastNumber { get; set; }
}
