using System.Net;
using System.Net.Http.Json;
using PiranhaCommerce.Ecommerce;
using PiranhaCommerce.Shipping.Manual;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>Shipping methods priced by the manual provider, as most tests want: one price everywhere.</summary>
internal static class ShippingTest
{
    /// <summary>Creates the method and gives it one rate for every country, weight and basket value. Returns the create response.</summary>
    public static async Task<HttpResponseMessage> PostMethodAsync(HttpClient c, ShippingMethodInput input, decimal price)
    {
        var r = await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods", input);
        if (r.StatusCode != HttpStatusCode.Created) return r;
        var body = await r.Content.ReadAsStringAsync();
        r.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"); // so the caller can read it again
        var m = System.Text.Json.JsonSerializer.Deserialize<ShippingMethodDto>(body, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
        var set = await c.PutAsJsonAsync($"/api/v1/shipping-manual/methods/{m.Id}/rates", new ManualShippingRatesInput { Rates = [new() { CountryCode = "*", Price = price }] });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        return r;
    }
}
