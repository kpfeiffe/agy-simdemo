using System;

namespace SimDemo.Domain;

public struct GeoLocation
{
    public double Latitude { get; set; }  // Degrees (-90 to +90)
    public double Longitude { get; set; } // Degrees (-180 to +180)
    public double AltitudeMeters { get; set; } // Meters above MSL

    public GeoLocation(double lat, double lon, double altMeters = 0.0)
    {
        Latitude = lat;
        Longitude = lon;
        AltitudeMeters = altMeters;
    }

    /// <summary>
    /// Calculates Haversine distance in meters between two geolocations.
    /// </summary>
    public double DistanceToMeters(GeoLocation other)
    {
        const double EarthRadiusMeters = 6371000.0;
        double dLat = DegreesToRadians(other.Latitude - Latitude);
        double dLon = DegreesToRadians(other.Longitude - Longitude);

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(DegreesToRadians(Latitude)) * Math.Cos(DegreesToRadians(other.Latitude)) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        double horizontalDistance = EarthRadiusMeters * c;

        double altDiff = other.AltitudeMeters - AltitudeMeters;
        return Math.Sqrt(horizontalDistance * horizontalDistance + altDiff * altDiff);
    }

    /// <summary>
    /// Calculates Line-Of-Sight (LOS) horizon distance accounting for 4/3 Earth radius refraction.
    /// </summary>
    public static double CalculateRadarHorizonMeters(double alt1Meters, double alt2Meters)
    {
        const double EffectiveEarthRadiusMeters = 6371000.0 * (4.0 / 3.0);
        double h1 = Math.Max(0.0, alt1Meters);
        double h2 = Math.Max(0.0, alt2Meters);

        double horizon1 = Math.Sqrt(2 * EffectiveEarthRadiusMeters * h1);
        double horizon2 = Math.Sqrt(2 * EffectiveEarthRadiusMeters * h2);

        return horizon1 + horizon2;
    }

    private static double DegreesToRadians(double deg) => deg * (Math.PI / 180.0);
}
