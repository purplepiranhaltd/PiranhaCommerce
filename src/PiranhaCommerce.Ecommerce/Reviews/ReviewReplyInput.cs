using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ReviewReplyInput
{
    /// <summary>The shop's answer, as plain text. Sending another replaces the first.</summary>
    [Required, StringLength(2000, MinimumLength = 1)]
    public string Body { get; set; } = "";
}
