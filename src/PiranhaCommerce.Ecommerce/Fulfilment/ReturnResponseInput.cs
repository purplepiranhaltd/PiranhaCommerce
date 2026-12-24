using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Staff's answer to a request. The note is shown to the buyer.</summary>
public sealed class ReturnResponseInput
{
    [StringLength(1000)] public string? Note { get; set; }
}
