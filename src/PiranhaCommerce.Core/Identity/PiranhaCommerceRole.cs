using Microsoft.AspNetCore.Identity;

namespace PiranhaCommerce.Core.Identity;

public class PiranhaCommerceRole : IdentityRole<Guid>
{
    public PiranhaCommerceRole() { }
    public PiranhaCommerceRole(string name) : base(name) { }
}
