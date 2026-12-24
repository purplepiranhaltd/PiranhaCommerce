using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Email.Smtp;

public sealed class EmailTemplateInput
{
    [Required, StringLength(250)] public string Subject { get; set; } = "";
    [Required, StringLength(100_000)] public string TextBody { get; set; } = "";
    [StringLength(200_000)] public string? HtmlBody { get; set; }
}
