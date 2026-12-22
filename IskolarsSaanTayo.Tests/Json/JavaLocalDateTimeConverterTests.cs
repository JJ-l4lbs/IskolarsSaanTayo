using System.Text.Json;
using IskolarsSaanTayo.Json;
using IskolarsSaanTayo.Models;
using Xunit;

namespace IskolarsSaanTayo.Tests.Json;

public class JavaLocalDateTimeConverterTests
{
    private static DateTime SampleTimestamp => new DateTime(2026, 12, 22, 13, 45, 30, 123, DateTimeKind.Unspecified).AddTicks(4567);

    [Theory]
    [MemberData(nameof(OptionsData))]
    public void Serialize_WritesExpectedFormat(JsonSerializerOptions options)
    {
        string json = JsonSerializer.Serialize(SampleTimestamp, options);

        Assert.Equal("\"2026-12-22T13:45:30.1234567\"", json);
    }

    [Theory]
    [MemberData(nameof(OptionsData))]
    public void Deserialize_RoundTripsDateTime(JsonSerializerOptions options)
    {
        string json = JsonSerializer.Serialize(SampleTimestamp, options);

        DateTime result = JsonSerializer.Deserialize<DateTime>(json, options);

        Assert.Equal(SampleTimestamp, result);
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    public void Deserialize_WhitespaceOrEmptyString_ReturnsDefaultDateTime(string json)
    {
        DateTime result = JsonSerializer.Deserialize<DateTime>(json, JsonOptions.Default);

        Assert.Equal(default, result);
    }

    [Theory]
    [MemberData(nameof(OptionsData))]
    public void PlaceRating_RoundTripsThroughSerializer(JsonSerializerOptions options)
    {
        var rating = new PlaceRating
        {
            PlaceId = "place-1",
            UserId = "user-1",
            Stars = 5,
            Comment = "Great study spot",
            Timestamp = SampleTimestamp
        };

        string json = JsonSerializer.Serialize(rating, options);
        var result = JsonSerializer.Deserialize<PlaceRating>(json, options);

        Assert.NotNull(result);
        Assert.Equal(rating.PlaceId, result!.PlaceId);
        Assert.Equal(rating.UserId, result.UserId);
        Assert.Equal(rating.Stars, result.Stars);
        Assert.Equal(rating.Comment, result.Comment);
        Assert.Equal(rating.Timestamp, result.Timestamp);
    }

    [Fact]
    public void Default_UsesCamelCaseAndIsNotIndented()
    {
        var rating = new PlaceRating { PlaceId = "p1", UserId = "u1", Stars = 4, Comment = "ok", Timestamp = SampleTimestamp };

        string json = JsonSerializer.Serialize(rating, JsonOptions.Default);

        Assert.Contains("\"placeId\"", json);
        Assert.DoesNotContain("\n", json);
    }

    [Fact]
    public void Indented_IsIndentedAndCaseInsensitiveOnRead()
    {
        var rating = new PlaceRating { PlaceId = "p1", UserId = "u1", Stars = 4, Comment = "ok", Timestamp = SampleTimestamp };
        string json = JsonSerializer.Serialize(rating, JsonOptions.Indented);
        Assert.Contains("\n", json);

        string pascalJson = "{\"PlaceId\":\"p2\",\"USERID\":\"u2\",\"Stars\":3,\"comment\":\"fine\",\"TIMESTAMP\":\"2026-12-22T13:45:30.1234567\"}";
        var result = JsonSerializer.Deserialize<PlaceRating>(pascalJson, JsonOptions.Indented);

        Assert.NotNull(result);
        Assert.Equal("p2", result!.PlaceId);
        Assert.Equal("u2", result.UserId);
        Assert.Equal(3, result.Stars);
        Assert.Equal("fine", result.Comment);
        Assert.Equal(SampleTimestamp, result.Timestamp);
    }

    public static IEnumerable<object[]> OptionsData()
    {
        yield return [JsonOptions.Default];
        yield return [JsonOptions.Indented];
    }
}
