using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Catalog.Admin;

namespace PiranhaCommerce.IntegrationTests;

[Collection(OrderSettings.Name)]
public partial class AdminTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    [GeneratedRegex(@"<input[^>]*name=""__RequestVerificationToken""[^>]*value=""([^""]+)""")]
    private static partial Regex TokenRegex();

    private HttpClient NewBrowser() => factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });

    private static async Task<string> AntiforgeryTokenAsync(HttpResponseMessage page)
    {
        var m = TokenRegex().Match(await page.Content.ReadAsStringAsync());
        Assert.True(m.Success, "antiforgery token not found in login form");
        return m.Groups[1].Value;
    }

    private static async Task<HttpResponseMessage> PostLoginAsync(HttpClient browser, string email, string password, string? returnUrl = null)
    {
        var form = await browser.GetAsync("/admin/login");
        var token = await AntiforgeryTokenAsync(form);
        return await browser.PostAsync("/admin/login" + (returnUrl is null ? "" : $"?returnUrl={Uri.EscapeDataString(returnUrl)}"),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["_handler"] = "login",
                ["Input.Email"] = email,
                ["Input.Password"] = password,
            }));
    }

    [Fact]
    public async Task A_staff_manager_is_not_offered_what_only_an_administrator_may_do()
    {
        var manager = await factory.CreateStaffWithRoleAsync(PiranhaCommerce.Core.Identity.Permissions.StaffManage);
        Guid adminId;
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<PiranhaCommerce.Core.Identity.PiranhaCommerceUser>>();
            adminId = (await users.FindByEmailAsync(PiranhaCommerceFactory.AdminEmail))!.Id;
        }
        var browser = NewBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await PostLoginAsync(browser, manager.Email, manager.Password)).StatusCode);

        var administrator = await (await browser.GetAsync($"/admin/staff/{adminId}")).Content.ReadAsStringAsync();
        Assert.Contains("only an administrator can change them", administrator);
        Assert.DoesNotContain(">Save<", administrator);
        Assert.DoesNotContain("New password", administrator);

        var newPerson = await (await browser.GetAsync("/admin/staff/new")).Content.ReadAsStringAsync();
        Assert.Matches(@"<input(?=[^>]*type=""checkbox"")(?=[^>]*disabled)[^>]*>\s*(<!--!-->\s*)?Administrator", newPerson);
    }
    private async Task<string> DescribeAdminAsync()
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<PiranhaCommerce.Core.Identity.PiranhaCommerceUser>>();
        var u = await users.FindByEmailAsync(PiranhaCommerceFactory.AdminEmail);
        if (u is null) return "user NOT FOUND";
        return $"active={u.Active} lockoutEnd={u.LockoutEnd?.ToString() ?? "none"} failedCount={u.AccessFailedCount} " +
               $"passwordOk={await users.CheckPasswordAsync(u, PiranhaCommerceFactory.AdminPassword)} inRole={await users.IsInRoleAsync(u, PiranhaCommerce.Core.Identity.PiranhaCommerceRoles.Administrator)}";
    }

    /// <summary>Signs in as the seeded admin and fails with the server's answer if that did not work (rather than a later, confusing 302).</summary>
    private async Task SignInAsync(HttpClient browser)
    {
        var login = await PostLoginAsync(browser, PiranhaCommerceFactory.AdminEmail, PiranhaCommerceFactory.AdminPassword);
        if (login.StatusCode != HttpStatusCode.Redirect)
        {
            var body = await login.Content.ReadAsStringAsync();
            var error = System.Text.RegularExpressions.Regex.Match(body, "pc-error[^>]*>([^<]+)").Groups[1].Value;
            Assert.Fail($"Sign-in did not succeed: HTTP {(int)login.StatusCode}. Page said: '{error}'. Account state: {await DescribeAdminAsync()}");
        }
    }

    [Fact]
    public async Task Plugin_page_assembly_is_registered_with_the_admin()
    {
        var assemblies = factory.Services.GetServices<AdminPageAssembly>().Select(a => a.Assembly).ToList();
        Assert.Contains(typeof(CatalogAdminPlugin).Assembly, assemblies);

        // ...and its @page routes are actually mapped as endpoints, not just its menu entry.
        var routes = factory.Services.GetServices<EndpointDataSource>()
            .SelectMany(d => d.Endpoints).OfType<RouteEndpoint>()
            .Select(e => e.RoutePattern.RawText).ToList();
        Assert.Contains("/admin/catalog/products", routes);
        Assert.Contains("/admin/catalog/products/new", routes);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Blazor_script_is_served_so_the_admin_can_become_interactive()
    {
        var response = await NewBrowser().GetAsync("/_framework/blazor.web.js");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("javascript", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Admin_pages_redirect_anonymous_users_to_login()
    {
        var response = await NewBrowser().GetAsync("/admin/catalog/products");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!;
        Assert.Equal("/admin/login", location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString.Split('?')[0]);
        Assert.Contains("returnUrl=%2Fadmin%2Fcatalog%2Fproducts", location.ToString());
    }

    [Fact]
    public async Task Login_page_renders_for_anonymous_users()
    {
        var response = await NewBrowser().GetAsync("/admin/login");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Sign in", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Wrong_password_shows_error_and_does_not_sign_in()
    {
        var browser = NewBrowser();
        var response = await PostLoginAsync(browser, PiranhaCommerceFactory.AdminEmail, "wrong");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Invalid email or password", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/admin")).StatusCode);
    }

    [Fact]
    public async Task Admin_can_sign_in_and_see_plugin_pages_and_menu()
    {
        var browser = NewBrowser();
        var login = await PostLoginAsync(browser, PiranhaCommerceFactory.AdminEmail, PiranhaCommerceFactory.AdminPassword, "/admin/catalog/products");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/admin/catalog/products", login.Headers.Location?.ToString().Replace("http://localhost", ""));

        var products = await browser.GetAsync("/admin/catalog/products");
        Assert.Equal(HttpStatusCode.OK, products.StatusCode);
        var html = await products.Content.ReadAsStringAsync();
        Assert.Contains("<h1>Products</h1>", html);

        var dashboard = await (await browser.GetAsync("/admin")).Content.ReadAsStringAsync();
        var plugins = await (await browser.GetAsync("/admin/system/plugins")).Content.ReadAsStringAsync();
        Assert.Contains("Ecommerce Admin", plugins);            // plugin listed
        Assert.DoesNotContain("Installed plugins", dashboard);
        Assert.Matches("<a(?=[^>]*class=\"pc-account)(?=[^>]*href=\"/admin/account/security\")[^>]*>", dashboard); // my account, from the signed-in person's name
        Assert.Contains("/admin/catalog/products", dashboard);  // plugin menu entry rendered
    }

    [Fact]
    public async Task The_menu_groups_reports_in_their_own_section_and_folds_every_section_but_the_current_one()
    {
        var browser = NewBrowser();
        await PostLoginAsync(browser, PiranhaCommerceFactory.AdminEmail, PiranhaCommerceFactory.AdminPassword, "/admin");

        static string Section(string page, string key)
        {
            var start = page.IndexOf($"id=\"pc-nav-{key}\"", StringComparison.Ordinal);
            Assert.True(start >= 0, $"No {key} section in the menu.");
            return page[start..page.IndexOf("</div>", start, StringComparison.Ordinal)];
        }

        // Reports is a section of its own: Orders, Low stock and Negative stock, each from the package that owns the page.
        var dashboard = await (await browser.GetAsync("/admin")).Content.ReadAsStringAsync();
        var reports = Section(dashboard, "reports");
        Assert.Contains("href=\"/admin/orders/reports\"", reports);
        Assert.Contains("href=\"/admin/catalog/low-stock\"", reports);
        Assert.Contains("href=\"/admin/catalog/negative-stock\"", reports);
        Assert.DoesNotContain("low-stock", Section(dashboard, "catalog"));
        Assert.DoesNotContain("negative-stock", Section(dashboard, "catalog"));
        Assert.DoesNotContain("/admin/orders/reports", Section(dashboard, "orders"));

        // Locations are under Business, transfers under Inventory, and the shipping set-up under Configuration: none of them under Catalog or Orders.
        Assert.Contains("href=\"/admin/business/locations\"", Section(dashboard, "business"));
        Assert.Contains("href=\"/admin/inventory/stock-transfers\"", Section(dashboard, "inventory"));
        var configuration = Section(dashboard, "configuration");
        foreach (var href in new[] { "/admin/configuration/shipping-methods", "/admin/configuration/shipping-zones", "/admin/configuration/shipping-carriers" })
            Assert.Contains($"href=\"{href}\"", configuration);
        foreach (var gone in new[] { "business/locations", "inventory/stock-transfers" }) Assert.DoesNotContain(gone, Section(dashboard, "catalog"));
        Assert.DoesNotContain("shipping", Section(dashboard, "orders"));
        var promotions = Section(dashboard, "promotions");
        foreach (var href in new[] { "/admin/promotions/codes", "/admin/promotions/discounts", "/admin/promotions/sales", "/admin/promotions/group-discounts" })
        {
            Assert.Contains($"href=\"{href}\"", promotions);
            Assert.DoesNotContain(href, Section(dashboard, "orders"));
        }

        // System holds the plugins list, webhooks and the audit log; each of the last two comes from its own package.
        var system = Section(dashboard, "system");
        Assert.Contains("href=\"/admin/system/plugins\"", system);
        Assert.Contains("href=\"/admin/webhooks\"", system);
        Assert.Contains("href=\"/admin/audit\"", system);
        Assert.Contains("href=\"/admin/staff/api-keys\"", system);

        // Staff is two pages: the people and the roles.
        var staff = Section(dashboard, "staff");
        Assert.Contains("href=\"/admin/staff\"", staff);
        Assert.Contains("href=\"/admin/staff/roles\"", staff);
        Assert.DoesNotContain("api-keys", staff);
        var people = await (await browser.GetAsync("/admin/staff")).Content.ReadAsStringAsync();
        Assert.Contains("<h1>People</h1>", people);
        // The foot of the menu names the signed-in person above their address.
        Assert.Matches($"(?s)class=\"pc-account-name\".{{0,80}}?<span[^>]*>Administrator</span>.{{0,40}}?<small[^>]*>{System.Text.RegularExpressions.Regex.Escape(PiranhaCommerceFactory.AdminEmail)}</small>", people);
        Assert.Contains("<th>Active</th>", people);
        // The list only shows people: changes are made on each person's own page, reached by their edit button.
        Assert.DoesNotContain("type=\"checkbox\"", people);
        Assert.Contains("New person", people);
        var rows = System.Text.RegularExpressions.Regex.Matches(people, "(?s)<tr.*?</tr>").Select(m => m.Value).ToList();
        var mine = Assert.Single(rows, r => r.Contains("(you)"));
        var own = System.Text.RegularExpressions.Regex.Match(mine, "href=\"(/admin/staff/[0-9a-f-]{36})\"").Groups[1].Value;
        // On your own page you cannot switch yourself off.
        var editSelf = await (await browser.GetAsync(own)).Content.ReadAsStringAsync();
        Assert.Contains("<h1>Edit person</h1>", editSelf);
        Assert.Matches("<input[^>]*id=\"staff-active\"[^>]*disabled", editSelf);
        Assert.Contains("<h1>Roles</h1>", await (await browser.GetAsync("/admin/staff/roles")).Content.ReadAsStringAsync());

        // Every section has an icon, and on the dashboard they are all closed.
        Assert.Equal(11, System.Text.RegularExpressions.Regex.Matches(dashboard, "class=\"pc-nav-toggle\"").Count); // including the admin's own Staff and System sections
        Assert.Equal(System.Text.RegularExpressions.Regex.Matches(dashboard, "class=\"pc-nav-toggle").Count, System.Text.RegularExpressions.Regex.Matches(dashboard, "aria-expanded=\"false\"").Count);
        Assert.Contains("<svg class=\"pc-icon\"", dashboard);

        // On a page, its own section is the one open, and Reports > Orders is the current entry, not Orders > All orders.
        var page = await (await browser.GetAsync("/admin/orders/reports")).Content.ReadAsStringAsync();
        Assert.Matches("aria-expanded=\"true\"[^>]*aria-controls=\"pc-nav-reports\"|aria-controls=\"pc-nav-reports\"[^>]*aria-expanded=\"true\"", page);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, "aria-expanded=\"true\""));
        Assert.Contains("class=\"pc-nav-link active\" href=\"/admin/orders/reports\"", page);
        Assert.DoesNotContain("class=\"pc-nav-link active\" href=\"/admin/orders\"", page);
    }

    [Fact]
    public async Task Product_edit_page_shows_the_ecommerce_panel_only_for_saved_products()
    {
        var api = await factory.CreateAuthenticatedApiClientAsync();
        var created = await api.PostAsJsonAsync("/api/v1/products", new PiranhaCommerce.Catalog.ProductInput { Name = "Panel test", Price = 1m });
        var product = (await created.Content.ReadFromJsonAsync<PiranhaCommerce.Catalog.ProductDto>())!;

        var browser = NewBrowser();
        await SignInAsync(browser);

        var existing = await (await browser.GetAsync($"/admin/catalog/products/{product.Id}")).Content.ReadAsStringAsync();
        Assert.Contains("Online store", existing);
        Assert.Contains("Customer group prices", existing);
        Assert.Contains("<h2 style=\"margin-top:0\">Categories</h2>", existing); // Catalog panel in its own slot           // Ecommerce panel rendered inside the Catalog page
        Assert.Contains("<h2 style=\"margin-top:0\">Barcodes</h2>", existing);
        Assert.Contains("<h2 style=\"margin-top:0\">Options and variants</h2>", existing);
        Assert.Contains("<h2 style=\"margin-top:0\">Pictures</h2>", existing);
        Assert.Contains("<h2 style=\"margin-top:0\">Quantity prices</h2>", existing);
        Assert.Contains("<h2 style=\"margin-top:0\">Related and cross-sell products</h2>", existing);
        var transfer = await (await browser.GetAsync("/admin/catalog/import-export")).Content.ReadAsStringAsync();
        Assert.Contains("Download CSV", transfer);
        Assert.Contains("Check the file", transfer);
        Assert.Contains("Audit log", await (await browser.GetAsync("/admin/audit")).Content.ReadAsStringAsync());
        Assert.Contains("Reports", await (await browser.GetAsync("/admin/orders/reports")).Content.ReadAsStringAsync());
        Assert.Contains("Low stock", await (await browser.GetAsync("/admin/catalog/low-stock")).Content.ReadAsStringAsync());
        Assert.Contains("<h2 style=\"margin-top:0\">Stock</h2>", existing);
        Assert.Contains("<h2 style=\"margin-top:0\">Warranty</h2>", existing); // third-party plugin panel in a core page
        Assert.Contains("Published on the online store", existing);

        var isNew = await (await browser.GetAsync("/admin/catalog/products/new")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Published on the online store", isNew);
        Assert.Contains("Save the product to configure", isNew);
    }

    [Fact]
    public async Task Non_admin_user_cannot_use_the_admin_area()
    {
        var (email, password) = await factory.CreateReadOnlyUserAsync();
        var browser = NewBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await PostLoginAsync(browser, email, password)).StatusCode);

        // A viewer may open the catalogue but not the staff page: the admin says so rather than showing it.
        var page = await browser.GetAsync("/admin/staff");
        Assert.Equal(HttpStatusCode.Redirect, page.StatusCode);
        Assert.Contains("/admin/not-allowed", page.Headers.Location!.OriginalString);
    }

    [Theory]
    [InlineData("//evil.example/x")]
    [InlineData("https://evil.example/x")]
    [InlineData("/\\evil.example")]
    public async Task Login_ignores_non_local_return_urls(string returnUrl)
    {
        var login = await PostLoginAsync(NewBrowser(), PiranhaCommerceFactory.AdminEmail, PiranhaCommerceFactory.AdminPassword, returnUrl);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.DoesNotContain("evil.example", login.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Categories_page_renders_and_is_in_the_menu()
    {
        var browser = NewBrowser();
        await SignInAsync(browser);
        var page = await browser.GetAsync("/admin/catalog/categories");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("<h1>Categories</h1>", await page.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Stock_location_and_negative_stock_pages_render()
    {
        var browser = NewBrowser();
        await SignInAsync(browser);

        var locations = await browser.GetAsync("/admin/business/locations");
        Assert.Equal(HttpStatusCode.OK, locations.StatusCode);
        Assert.Contains("<h1>Locations</h1>", await locations.Content.ReadAsStringAsync());

        var negative = await browser.GetAsync("/admin/catalog/negative-stock");
        Assert.Equal(HttpStatusCode.OK, negative.StatusCode);
        Assert.Contains("<h1>Negative stock</h1>", await negative.Content.ReadAsStringAsync());

        var transfers = await browser.GetAsync("/admin/inventory/stock-transfers");
        Assert.Equal(HttpStatusCode.OK, transfers.StatusCode);
        Assert.Contains("<h1>Stock transfers</h1>", await transfers.Content.ReadAsStringAsync());

        // Staff locations moved to each person's own page.
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/admin/catalog/staff-locations")).StatusCode);
    }

    [Fact]
    public async Task Customer_pages_render_and_the_edit_page_shows_the_address_panel_only_for_saved_customers()
    {
        var api = await factory.CreateAuthenticatedApiClientAsync();
        var created = await api.PostAsJsonAsync("/api/v1/customers",
            new PiranhaCommerce.Customers.CustomerInput { Email = $"admin-{Guid.NewGuid():N}@example.com", LastName = "Panel" });
        var customer = (await created.Content.ReadFromJsonAsync<PiranhaCommerce.Customers.CustomerDto>())!;

        var browser = NewBrowser();
        await SignInAsync(browser);

        var list = await browser.GetAsync("/admin/customers");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var listHtml = await list.Content.ReadAsStringAsync();
        Assert.Contains("<h1>Customers</h1>", listHtml);
        Assert.Contains("<th>Sign-in</th>", listHtml);

        var existing = await (await browser.GetAsync($"/admin/customers/{customer.Id}")).Content.ReadAsStringAsync();
        Assert.Contains("<h2 style=\"margin-top:0\">Addresses</h2>", existing);   // contributed through the customer slot
        Assert.Contains("<h2 style=\"margin-top:0\">Privacy</h2>", existing);
        Assert.Contains("<h2 style=\"margin-top:0\">Sign-in</h2>", existing);
        Assert.Contains("<h2 style=\"margin-top:0\">Customer groups</h2>", existing);
        Assert.Contains("<h1>Customer groups</h1>", await (await browser.GetAsync("/admin/customers/groups")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Group category discounts</h1>", await (await browser.GetAsync("/admin/promotions/group-discounts")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Sales</h1>", await (await browser.GetAsync("/admin/promotions/sales")).Content.ReadAsStringAsync());
        Assert.Contains("Erase personal data", existing);

        var fresh = await (await browser.GetAsync("/admin/customers/new")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("<h2 style=\"margin-top:0\">Addresses</h2>", fresh);
        Assert.DoesNotContain("Erase personal data", fresh);
        Assert.Contains("Save the customer to manage their addresses.", fresh);
    }

    [Fact]
    public async Task The_menu_shows_a_count_beside_what_is_waiting_for_a_person_and_the_new_lists_render()
    {
        // Money the provider reports for an order that does not exist waits on the unreconciled list.
        var body = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new TestGateway.WireEvent("payment", Guid.NewGuid(), 5m, "GBP", "ch_" + Guid.NewGuid().ToString("N")[..8]),
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        var hook = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/webhooks/testpay") { Content = new ByteArrayContent(body) };
        hook.Content.Headers.ContentType = new("application/json");
        hook.Headers.Add("X-Test-Signature", TestGateway.Sign(body));
        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().SendAsync(hook)).StatusCode);

        var browser = NewBrowser();
        await SignInAsync(browser);
        var page = await (await browser.GetAsync("/admin/orders/unreconciled")).Content.ReadAsStringAsync();
        Assert.Contains("class=\"pc-badge\"", page);
        Assert.Contains("waiting", page);

        Assert.Contains("<h1>Disputes</h1>", await (await browser.GetAsync("/admin/orders/disputes")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Return requests</h1>", await (await browser.GetAsync("/admin/orders/return-requests")).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Order_pages_render_with_a_copy_of_the_sale_and_the_allowed_stage_buttons()
    {
        var api = await factory.CreateAuthenticatedApiClientAsync();
        var product = (await (await api.PostAsJsonAsync("/api/v1/products",
            new PiranhaCommerce.Catalog.ProductInput { Name = "Admin order " + Guid.NewGuid().ToString("N")[..8], Price = 12.5m })).Content
            .ReadFromJsonAsync<PiranhaCommerce.Catalog.ProductDto>())!;
        await api.PutAsJsonAsync($"/api/v1/products/{product.Id}/listing", new PiranhaCommerce.Ecommerce.ProductListingInput { Published = true });
        await api.PostAsJsonAsync($"/api/v1/products/{product.Id}/stock/adjustments", new PiranhaCommerce.Catalog.StockAdjustmentInput { Delta = 5, Reason = "Delivery" });
        var basket = (await (await api.PostAsJsonAsync("/api/v1/baskets", new PiranhaCommerce.Ecommerce.BasketCreateInput())).Content
            .ReadFromJsonAsync<PiranhaCommerce.Ecommerce.BasketDto>(Json))!;
        await api.PutAsJsonAsync($"/api/v1/baskets/{basket.Id}/lines/{product.Id}", new PiranhaCommerce.Ecommerce.BasketLineInput { Quantity = 2 });
        var email = $"adminorder-{Guid.NewGuid():N}@example.com";
        var placed = await api.PostAsJsonAsync($"/api/v1/baskets/{basket.Id}/checkout", new PiranhaCommerce.Ecommerce.CheckoutInput
        {
            Email = email,
            ShippingAddress = new PiranhaCommerce.Customers.AddressInput { Recipient = "Ada", Line1 = "1 High St", City = "Leeds", CountryCode = "GB" },
        });
        var order = (await placed.Content.ReadFromJsonAsync<PiranhaCommerce.Ecommerce.OrderDto>(Json))!;

        var browser = NewBrowser();
        await SignInAsync(browser);

        var list = await (await browser.GetAsync("/admin/orders")).Content.ReadAsStringAsync();
        Assert.Contains("<h1>Orders</h1>", list);
        Assert.Contains(order.Reference, list);

        var detail = await browser.GetAsync($"/admin/orders/{order.Id}");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var html = await detail.Content.ReadAsStringAsync();
        Assert.Contains($"Order {order.Reference}", html);
        Assert.Contains(product.Name, html);
        Assert.Contains("25.00", html);                // 2 x 12.50
        Assert.Contains("1 High St", html);
        Assert.Contains("Mark as processing", html);
        Assert.Contains("Cancel order", html);
        Assert.DoesNotContain("Mark as completed", html); // cannot skip a stage
        Assert.Contains("<h2 style=\"margin-top:0\">Sending</h2>", html);
        Assert.Contains("<h2 style=\"margin-top:0\">Returns</h2>", html);
        Assert.Contains("Move the order to Processing", html);

        Assert.Contains("Payment: Unpaid", html);
        Assert.Contains("Record payment", html);
        Assert.Contains("Shipping", html);
        Assert.Contains("Tax", html);
        var shipping = await (await browser.GetAsync("/admin/configuration/shipping-methods")).Content.ReadAsStringAsync();
        Assert.Contains("<h1>Shipping methods</h1>", shipping);
        Assert.Contains("When it is offered", shipping); // the rules, with zones, groups and categories loaded
        Assert.DoesNotContain("Could not load", shipping);
        Assert.Contains("<h1>Back-in-stock requests</h1>", await (await browser.GetAsync("/admin/orders/stock-alerts")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Wishlists</h1>", await (await browser.GetAsync("/admin/orders/wishlists")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Product reviews</h1>", await (await browser.GetAsync("/admin/orders/reviews")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Shipping zones</h1>", await (await browser.GetAsync("/admin/configuration/shipping-zones")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Shipping carriers</h1>", await (await browser.GetAsync("/admin/configuration/shipping-carriers")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Tax rates</h1>", await (await browser.GetAsync("/admin/tax-manual/rates")).Content.ReadAsStringAsync());
        Assert.Contains("href=\"/admin/tax-manual/rates\"", await (await browser.GetAsync("/admin/orders/tax")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Tax</h1>", await (await browser.GetAsync("/admin/orders/tax")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Promotion codes</h1>", await (await browser.GetAsync("/admin/promotions/codes")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Discounts</h1>", await (await browser.GetAsync("/admin/promotions/discounts")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Webhooks</h1>", await (await browser.GetAsync("/admin/webhooks")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Gift vouchers</h1>", await (await browser.GetAsync("/admin/orders/vouchers")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Unreconciled payments</h1>", await (await browser.GetAsync("/admin/orders/unreconciled")).Content.ReadAsStringAsync());
        Assert.Contains("<h1>Email templates</h1>", await (await browser.GetAsync("/admin/email/templates")).Content.ReadAsStringAsync());
        Assert.Contains("Order confirmation", await (await browser.GetAsync("/admin/email/templates/order.confirmation")).Content.ReadAsStringAsync());

        var missing = await (await browser.GetAsync($"/admin/orders/{Guid.NewGuid()}")).Content.ReadAsStringAsync();
        Assert.Contains("That order no longer exists.", missing);
    }

    private static readonly System.Text.Json.JsonSerializerOptions Json =
        new(System.Text.Json.JsonSerializerDefaults.Web) { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

    /// <summary>
    /// ASP.NET Identity refuses a CORRECT password when resetting the failed-attempt counter loses a concurrency race against another
    /// simultaneous sign-in (an anti-guessing measure). A real user must not be told their password is wrong because of that.
    /// </summary>
    [Fact]
    public async Task Simultaneous_correct_sign_ins_after_a_typo_all_succeed()
    {
        var (email, password) = await factory.CreateReadOnlyUserAsync(); // own account: the shared admin must not be disturbed

        var typo = await PostLoginAsync(NewBrowser(), email, password + "x"); // leaves one failed attempt recorded
        Assert.Equal(HttpStatusCode.OK, typo.StatusCode);

        var results = await Task.WhenAll(Enumerable.Range(0, 15).Select(_ => PostLoginAsync(NewBrowser(), email, password)));

        Assert.All(results, r => Assert.Equal(HttpStatusCode.Redirect, r.StatusCode));
    }

    [Fact]
    public async Task Wrong_passwords_still_count_towards_lockout_and_never_succeed()
    {
        var (email, password) = await factory.CreateReadOnlyUserAsync();
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.OK, (await PostLoginAsync(NewBrowser(), email, "wrong-" + i)).StatusCode);

        var afterLockout = await PostLoginAsync(NewBrowser(), email, password); // even the right password is refused while locked out
        Assert.Equal(HttpStatusCode.OK, afterLockout.StatusCode);
        Assert.Contains("temporarily locked", await afterLockout.Content.ReadAsStringAsync());
    }
}
