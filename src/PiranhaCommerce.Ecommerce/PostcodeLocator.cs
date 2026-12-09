using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A place on the earth, in degrees.</summary>
public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    /// <summary>Straight-line distance in kilometres.</summary>
    public double KilometresTo(GeoPoint other)
    {
        static double Rad(double d) => d * Math.PI / 180;
        var (dLat, dLon) = (Rad(other.Latitude - Latitude), Rad(other.Longitude - Longitude));
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(Rad(Latitude)) * Math.Cos(Rad(other.Latitude)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}

/// <summary>
/// Turns a postcode into a place, for the rule that sends an order from the location nearest the buyer. Only the postcode is given, never a
/// name or an address. Replace it by registering your own (<c>services.AddSingleton&lt;IPostcodeLocator, T&gt;()</c>) to use another service
/// or your own data. Return null when the postcode is not known; do not throw for that.
/// </summary>
public interface IPostcodeLocator
{
    Task<GeoPoint?> LocateAsync(string postcode, CancellationToken ct = default);
}

public sealed class PostcodeLookupOptions
{
    public const string SectionName = "PiranhaCommerce:Ecommerce:PostcodeLookup";

    /// <summary>The postcodes.io service, which is free and open source. Point it at your own copy to keep postcodes inside your network.</summary>
    public string BaseUrl { get; set; } = "https://api.postcodes.io";

    /// <summary>Longest to wait for an answer. A slow service must not slow checkout down: the order is then sent by priority order.</summary>
    public int TimeoutSeconds { get; set; } = 3;
}

/// <summary>Looks a UK postcode up on postcodes.io. Answers are kept, so a postcode is asked about once.</summary>
internal sealed class PostcodesIoLocator(IHttpClientFactory http, ILogger<PostcodesIoLocator> logger, TimeProvider? time = null) : IPostcodeLocator
{
    public const string HttpClientName = "PiranhaCommerce.Postcodes";
    private static readonly TimeSpan Found = TimeSpan.FromDays(30), NotFound = TimeSpan.FromMinutes(10);
    private const int MostKept = 5000;

    private readonly ConcurrentDictionary<string, (GeoPoint? Point, DateTimeOffset Until)> _kept = new();
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public async Task<GeoPoint?> LocateAsync(string postcode, CancellationToken ct = default)
    {
        var key = PiranhaCommerce.Catalog.UkPostcode.Normalise(postcode);
        if (key is null) return null;
        var now = _time.GetUtcNow();
        if (_kept.TryGetValue(key, out var hit) && hit.Until > now) return hit.Point;

        GeoPoint? point = null;
        var keep = NotFound; // a failure is remembered briefly, so a service that is down is not asked again for every order
        try
        {
            var client = http.CreateClient(HttpClientName);
            using var response = await client.GetAsync($"postcodes/{Uri.EscapeDataString(key)}", ct);
            if (response.IsSuccessStatusCode && await response.Content.ReadFromJsonAsync<Answer>(ct) is { Result: { Latitude: { } lat, Longitude: { } lon } })
            {
                point = new GeoPoint(lat, lon);
                keep = Found;
            }
            else if (!response.IsSuccessStatusCode && (int)response.StatusCode != 404)
                logger.LogWarning("The postcode service answered {Status}.", (int)response.StatusCode); // never the postcode itself
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException && !ct.IsCancellationRequested)
        {
            logger.LogWarning("The postcode service could not be reached ({Reason}); orders are sent by priority order meanwhile.", ex.GetType().Name);
        }

        if (_kept.Count >= MostKept) _kept.Clear();
        _kept[key] = (point, now + keep);
        return point;
    }

    private sealed record Answer([property: JsonPropertyName("result")] Place? Result);
    private sealed record Place([property: JsonPropertyName("latitude")] double? Latitude, [property: JsonPropertyName("longitude")] double? Longitude);

    public static void Register(IServiceCollection services)
    {
        services.AddHttpClient(HttpClientName).ConfigureHttpClient((sp, c) =>
        {
            var o = sp.GetRequiredService<IOptions<PostcodeLookupOptions>>().Value;
            c.BaseAddress = new Uri(o.BaseUrl.TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(Math.Clamp(o.TimeoutSeconds, 1, 30));
            c.DefaultRequestHeaders.UserAgent.ParseAdd("PiranhaCommerce");
        }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
    }
}