namespace PiranhaCommerce.Email.Smtp;

/// <summary>
/// The words of one email, kept by the SMTP package (so they are edited in its admin section). The key is the email's template key.
/// Subject, text and HTML are Liquid templates over the email's variables. Only edited templates have a row: the rest use the built-in
/// defaults, and "reset" simply deletes the row.
/// </summary>
public class SmtpEmailTemplate
{
    public required string Key { get; set; }
    public required string Subject { get; set; }
    public required string TextBody { get; set; }
    public string? HtmlBody { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
    public string? UpdatedBy { get; set; }
}
