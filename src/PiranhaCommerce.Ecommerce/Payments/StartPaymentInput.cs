using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class StartPaymentInput
{
    [Required, StringLength(50)] public string Provider { get; set; } = "";
}
