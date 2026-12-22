using IskolarsSaanTayo.Constants;
using IskolarsSaanTayo.Validation;
using Xunit;

namespace IskolarsSaanTayo.Tests.Validation;

public class CoordinateValidatorTests
{
    [Theory]
    [InlineData(PlaceConstants.PupMainCampusLatitude, PlaceConstants.PupMainCampusLongitude)]
    [InlineData(-90.0, -180.0)]
    [InlineData(90.0, 180.0)]
    [InlineData(0.0, 0.0)]
    public void IsValidCoordinate_ReturnsTrueForValidCoordinates(double latitude, double longitude)
    {
        Assert.True(CoordinateValidator.IsValidCoordinate(latitude, longitude));
    }

    [Theory]
    [InlineData(-90.1, 0.0)]
    [InlineData(90.1, 0.0)]
    [InlineData(0.0, -180.1)]
    [InlineData(0.0, 180.1)]
    [InlineData(double.NaN, 0.0)]
    [InlineData(0.0, double.NaN)]
    [InlineData(double.PositiveInfinity, 0.0)]
    [InlineData(double.NegativeInfinity, 0.0)]
    [InlineData(0.0, double.PositiveInfinity)]
    [InlineData(0.0, double.NegativeInfinity)]
    public void IsValidCoordinate_ReturnsFalseForInvalidCoordinates(double latitude, double longitude)
    {
        Assert.False(CoordinateValidator.IsValidCoordinate(latitude, longitude));
    }

    [Fact]
    public void CalculateDistanceMeters_ReturnsZeroForIdenticalCoordinates()
    {
        double distance = CoordinateValidator.CalculateDistanceMeters(
            PlaceConstants.PupMainCampusLatitude,
            PlaceConstants.PupMainCampusLongitude,
            PlaceConstants.PupMainCampusLatitude,
            PlaceConstants.PupMainCampusLongitude);

        Assert.Equal(0.0, distance);
    }

    [Fact]
    public void CalculateDistanceMeters_ReturnsExpectedApproximateDistanceForOneDegreeLatitude()
    {
        double distance = CoordinateValidator.CalculateDistanceMeters(0.0, 0.0, 1.0, 0.0);

        Assert.InRange(distance, 111_000.0, 111_400.0);
    }

    [Fact]
    public void CalculateDistanceMeters_ReturnsExpectedApproximateDistanceForNearbyPoint()
    {
        // ~0.0045 degrees of latitude ≈ 500 m
        double distance = CoordinateValidator.CalculateDistanceMeters(
            PlaceConstants.PupMainCampusLatitude,
            PlaceConstants.PupMainCampusLongitude,
            PlaceConstants.PupMainCampusLatitude + 0.0045,
            PlaceConstants.PupMainCampusLongitude);

        Assert.InRange(distance, 450.0, 550.0);
    }

    [Theory]
    [InlineData(-90.1, 0.0, 0.0, 0.0)]
    [InlineData(0.0, 0.0, 90.1, 0.0)]
    [InlineData(double.NaN, 0.0, 0.0, 0.0)]
    [InlineData(0.0, 0.0, 0.0, double.PositiveInfinity)]
    public void CalculateDistanceMeters_ThrowsForInvalidCoordinates(
        double lat1,
        double lng1,
        double lat2,
        double lng2)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CoordinateValidator.CalculateDistanceMeters(lat1, lng1, lat2, lng2));
    }

    [Fact]
    public void IsWithinPupRadius_ReturnsTrueForPupMainCampusCenter()
    {
        Assert.True(CoordinateValidator.IsWithinPupRadius(
            PlaceConstants.PupMainCampusLatitude,
            PlaceConstants.PupMainCampusLongitude));
    }

    [Fact]
    public void IsWithinPupRadius_ReturnsTrueForPointApproximately500MetersAway()
    {
        Assert.True(CoordinateValidator.IsWithinPupRadius(
            PlaceConstants.PupMainCampusLatitude + 0.0045,
            PlaceConstants.PupMainCampusLongitude));
    }

    [Fact]
    public void IsWithinPupRadius_ReturnsFalseForPointApproximately1500MetersAway()
    {
        Assert.False(CoordinateValidator.IsWithinPupRadius(
            PlaceConstants.PupMainCampusLatitude + 0.0135,
            PlaceConstants.PupMainCampusLongitude));
    }

    [Fact]
    public void IsWithinPupRadius_RespectsBoundaryJustInsideAndOutside1000Meters()
    {
        // Compute exact latitude offsets for ~999 m and ~1001 m north/south of PUP.
        double metersPerDegreeLatitude = CoordinateValidator.CalculateDistanceMeters(0.0, 0.0, 1.0, 0.0);
        double insideOffset = 999.0 / metersPerDegreeLatitude;
        double outsideOffset = 1001.0 / metersPerDegreeLatitude;

        Assert.True(CoordinateValidator.IsWithinPupRadius(
            PlaceConstants.PupMainCampusLatitude + insideOffset,
            PlaceConstants.PupMainCampusLongitude));

        Assert.False(CoordinateValidator.IsWithinPupRadius(
            PlaceConstants.PupMainCampusLatitude + outsideOffset,
            PlaceConstants.PupMainCampusLongitude));
    }

    [Theory]
    [InlineData(double.NaN, 0.0, 1000.0)]
    [InlineData(0.0, double.PositiveInfinity, 1000.0)]
    [InlineData(90.1, 0.0, 1000.0)]
    [InlineData(PlaceConstants.PupMainCampusLatitude, PlaceConstants.PupMainCampusLongitude, double.NaN)]
    [InlineData(PlaceConstants.PupMainCampusLatitude, PlaceConstants.PupMainCampusLongitude, double.PositiveInfinity)]
    [InlineData(PlaceConstants.PupMainCampusLatitude, PlaceConstants.PupMainCampusLongitude, -1.0)]
    public void IsWithinPupRadius_ReturnsFalseForInvalidInputs(
        double latitude,
        double longitude,
        double maxRadiusMeters)
    {
        Assert.False(CoordinateValidator.IsWithinPupRadius(latitude, longitude, maxRadiusMeters));
    }
}
