using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Email.Mailjet;

internal sealed class MailjetTemplateEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        // What to build in Mailjet, and what is not yet linked. Staff who may change shop settings, as the other email settings.
        api.MapGet("/email/mailjet/templates", (IEmailTemplateCatalog catalog, IOptions<MailjetEmailOptions> options) =>
                Results.Ok(catalog.All.Select(t => new MailjetTemplateDto(t.Key, t.Name, t.Description, options.Value.Templates.TryGetValue(t.Key, out var id) ? id : null, t.Variables)).ToList()))
            .RequirePermission(Permissions.SettingsManage).WithTags("Email");
    }
}
