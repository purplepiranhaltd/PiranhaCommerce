namespace PiranhaCommerce.Email.Smtp;

public enum SmtpSecurity
{
    /// <summary>Upgrade to TLS if the server offers it, otherwise send in the clear. Convenient, but a network attacker can force the clear option: prefer <see cref="StartTls"/>.</summary>
    Auto = 0,

    /// <summary>Plain connection, then required TLS (usually port 587). The default.</summary>
    StartTls = 1,

    /// <summary>TLS from the first byte (usually port 465).</summary>
    SslOnConnect = 2,

    /// <summary>No encryption at all. Only for a mail catcher on your own machine (smtp4dev, Papercut): credentials and mail travel in the clear.</summary>
    None = 3,
}
