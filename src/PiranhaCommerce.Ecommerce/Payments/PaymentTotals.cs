namespace PiranhaCommerce.Ecommerce;

public static class PaymentTotals
{
    public static PaymentStatus StatusOf(decimal orderTotal, decimal paid, decimal refunded)
    {
        var net = paid - refunded;
        if (net <= 0) return refunded > 0 ? PaymentStatus.Refunded : PaymentStatus.Unpaid;
        return net >= orderTotal ? PaymentStatus.Paid : PaymentStatus.PartlyPaid;
    }
}
