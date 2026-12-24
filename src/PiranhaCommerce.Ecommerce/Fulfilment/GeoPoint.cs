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
