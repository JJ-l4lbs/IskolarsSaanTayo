using System.Text.Json;
using IskolarsSaanTayo.Json;
using IskolarsSaanTayo.Models;
using Xunit;

namespace IskolarsSaanTayo.Tests.Models;

public class PlaceSerializationTests
{
    [Fact]
    public void Deserialize_LegacyPlaceJsonWithoutGeospatialFields_SucceedsWithDefaults()
    {
        const string legacyJson = """
        {
          "placeId": "7999617f-b671-465a-bb8a-827f3479cec4",
          "name": "Cozy Cove",
          "category": "Chill & Fun",
          "description": "test",
          "photoUrl": "7999617f-b671-465a-bb8a-827f3479cec4.png",
          "budget": "Sakto Lang (₱100–150)",
          "venueType": "Air-Conditioned",
          "hasWifi": false,
          "hasCharging": true,
          "acceptsCash": true,
          "acceptsOnlinePayment": false
        }
        """;

        Place? place = JsonSerializer.Deserialize<Place>(legacyJson, JsonOptions.Default);

        Assert.NotNull(place);
        Assert.Equal("7999617f-b671-465a-bb8a-827f3479cec4", place!.PlaceId);
        Assert.Equal("Cozy Cove", place.Name);
        Assert.Equal("Chill & Fun", place.Category);
        Assert.Equal("test", place.Description);
        Assert.Equal("7999617f-b671-465a-bb8a-827f3479cec4.png", place.PhotoUrl);
        Assert.Equal("Sakto Lang (₱100–150)", place.Budget);
        Assert.Equal("Air-Conditioned", place.VenueType);
        Assert.False(place.HasWifi);
        Assert.True(place.HasCharging);
        Assert.True(place.AcceptsCash);
        Assert.False(place.AcceptsOnlinePayment);
        Assert.Null(place.Latitude);
        Assert.Null(place.Longitude);
        Assert.Equal(string.Empty, place.Address);
    }

    [Fact]
    public void RoundTrip_PlaceWithGeospatialFields_PreservesAllFields()
    {
        var place = new Place(
            "place-1",
            "Study Nook",
            "Study Nook",
            "Quiet corner",
            "photo.png",
            "Sakto Lang (₱100–150)",
            "Air-Conditioned",
            hasWifi: true,
            hasCharging: true,
            acceptsCash: true,
            acceptsOnlinePayment: false);
        place.UpdateLocation(14.5981, 121.0119, "PUP Main Campus, Sta. Mesa, Manila");

        string json = JsonSerializer.Serialize(place, JsonOptions.Default);
        Place? result = JsonSerializer.Deserialize<Place>(json, JsonOptions.Default);

        Assert.NotNull(result);
        Assert.Equal(place.PlaceId, result!.PlaceId);
        Assert.Equal(place.Name, result.Name);
        Assert.Equal(place.Category, result.Category);
        Assert.Equal(place.Description, result.Description);
        Assert.Equal(place.PhotoUrl, result.PhotoUrl);
        Assert.Equal(place.Budget, result.Budget);
        Assert.Equal(place.VenueType, result.VenueType);
        Assert.Equal(place.HasWifi, result.HasWifi);
        Assert.Equal(place.HasCharging, result.HasCharging);
        Assert.Equal(place.AcceptsCash, result.AcceptsCash);
        Assert.Equal(place.AcceptsOnlinePayment, result.AcceptsOnlinePayment);
        Assert.Equal(14.5981, result.Latitude);
        Assert.Equal(121.0119, result.Longitude);
        Assert.Equal("PUP Main Campus, Sta. Mesa, Manila", result.Address);
    }

    [Fact]
    public void UpdateLocation_UpdatesCoordinatesAndNormalizesNullAddress()
    {
        var place = new Place();

        place.UpdateLocation(14.5975, 121.0107, null);

        Assert.Equal(14.5975, place.Latitude);
        Assert.Equal(121.0107, place.Longitude);
        Assert.Equal(string.Empty, place.Address);
    }
}
