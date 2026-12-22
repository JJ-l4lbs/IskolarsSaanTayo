using System;
using IskolarsSaanTayo.Constants;

namespace IskolarsSaanTayo.Validation;

public static class CoordinateValidator
{
    private const double EarthMeanRadiusMeters = 6_371_000.0;

    public static bool IsValidCoordinate(double latitude, double longitude)
    {
        if (double.IsNaN(latitude) || double.IsInfinity(latitude) ||
            double.IsNaN(longitude) || double.IsInfinity(longitude))
        {
            return false;
        }

        if (latitude < -90.0 || latitude > 90.0 || longitude < -180.0 || longitude > 180.0)
        {
            return false;
        }

        return true;
    }

    public static double CalculateDistanceMeters(double lat1, double lng1, double lat2, double lng2)
    {
        if (!IsValidCoordinate(lat1, lng1))
        {
            throw new ArgumentOutOfRangeException(nameof(lat1), "Invalid coordinate pair for the first point.");
        }

        if (!IsValidCoordinate(lat2, lng2))
        {
            throw new ArgumentOutOfRangeException(nameof(lat2), "Invalid coordinate pair for the second point.");
        }

        double lat1Rad = DegreesToRadians(lat1);
        double lat2Rad = DegreesToRadians(lat2);
        double deltaLat = DegreesToRadians(lat2 - lat1);
        double deltaLng = DegreesToRadians(lng2 - lng1);

        double sinHalfLat = Math.Sin(deltaLat / 2.0);
        double sinHalfLng = Math.Sin(deltaLng / 2.0);

        double a = sinHalfLat * sinHalfLat +
                   Math.Cos(lat1Rad) * Math.Cos(lat2Rad) * sinHalfLng * sinHalfLng;
        double clampedA = Math.Clamp(a, 0.0, 1.0);
        double c = 2.0 * Math.Atan2(Math.Sqrt(clampedA), Math.Sqrt(1.0 - clampedA));

        return EarthMeanRadiusMeters * c;
    }

    public static bool IsWithinPupRadius(
        double latitude,
        double longitude,
        double maxRadiusMeters = PlaceConstants.MaxCampusRadiusMeters)
    {
        if (!IsValidCoordinate(latitude, longitude))
        {
            return false;
        }

        if (double.IsNaN(maxRadiusMeters) || double.IsInfinity(maxRadiusMeters) || maxRadiusMeters < 0.0)
        {
            return false;
        }

        return CalculateDistanceMeters(
            PlaceConstants.PupMainCampusLatitude,
            PlaceConstants.PupMainCampusLongitude,
            latitude,
            longitude) <= maxRadiusMeters;
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180.0);
}
