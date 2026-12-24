namespace PiranhaCommerce.Core.Identity;

public sealed record CredentialResult(CredentialStatus Status, PiranhaCommerceUser? User)
{
    public bool Succeeded => Status == CredentialStatus.Valid;
}
