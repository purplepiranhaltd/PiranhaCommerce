namespace PiranhaCommerce.Core.Email;

/// <summary>A sender that knows whether it is set up to send. A queue in front of it does not hold mail it could never send.</summary>
public interface IConfigurableEmailSender
{
    bool IsConfigured { get; }
}
