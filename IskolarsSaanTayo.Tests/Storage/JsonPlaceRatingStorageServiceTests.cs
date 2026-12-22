using System.IO;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Storage.Impl;
using Xunit;

namespace IskolarsSaanTayo.Tests.Storage;

public class JsonPlaceRatingStorageServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonPlaceRatingStorageService _service;

    public JsonPlaceRatingStorageServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "IskolarsSaanTayo.Tests", Guid.NewGuid().ToString("N"));
        _service = new JsonPlaceRatingStorageService(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ThrowsArgumentException_ForBlankBaseDir(string? baseDir)
    {
        Assert.Throws<ArgumentException>(() => new JsonPlaceRatingStorageService(baseDir!));
    }

    [Fact]
    public void LoadRatings_ReturnsEmptyList_WhenFileDoesNotExist()
    {
        var ratings = _service.LoadRatings("missing-place");

        Assert.NotNull(ratings);
        Assert.Empty(ratings);
    }

    [Fact]
    public void SaveRatings_AndLoadRatings_RoundTripsAllFields()
    {
        var timestamp = new DateTime(2026, 1, 2, 3, 4, 5, 678, DateTimeKind.Unspecified).AddTicks(9012);
        var ratings = new List<PlaceRating>
        {
            new PlaceRating
            {
                PlaceId = "place-1",
                UserId = "user-1",
                Stars = 5,
                Comment = "Great study spot",
                Timestamp = timestamp
            },
            new PlaceRating
            {
                PlaceId = "place-1",
                UserId = "user-2",
                Stars = 3,
                Comment = "A bit noisy",
                Timestamp = timestamp.AddDays(-1)
            }
        };

        _service.SaveRatings("place-1", ratings);

        var loaded = _service.LoadRatings("place-1");

        Assert.Equal(2, loaded.Count);
        Assert.Equal(ratings[0].PlaceId, loaded[0].PlaceId);
        Assert.Equal(ratings[0].UserId, loaded[0].UserId);
        Assert.Equal(ratings[0].Stars, loaded[0].Stars);
        Assert.Equal(ratings[0].Comment, loaded[0].Comment);
        Assert.Equal(ratings[0].Timestamp, loaded[0].Timestamp);
        Assert.Equal(ratings[1].UserId, loaded[1].UserId);
        Assert.Equal(ratings[1].Stars, loaded[1].Stars);
        Assert.Equal(ratings[1].Comment, loaded[1].Comment);
        Assert.Equal(ratings[1].Timestamp, loaded[1].Timestamp);
    }

    [Fact]
    public void SaveRatings_OverwritesExistingRatings()
    {
        _service.SaveRatings("place-1", new List<PlaceRating>
        {
            new PlaceRating("place-1", "user-1", 5, "Original")
        });

        _service.SaveRatings("place-1", new List<PlaceRating>
        {
            new PlaceRating("place-1", "user-2", 2, "Overwritten")
        });

        var loaded = _service.LoadRatings("place-1");

        Assert.Single(loaded);
        Assert.Equal("user-2", loaded[0].UserId);
        Assert.Equal(2, loaded[0].Stars);
        Assert.Equal("Overwritten", loaded[0].Comment);
    }

    [Fact]
    public void CorruptJson_ThrowsStorageReadException()
    {
        var placeDir = Path.Combine(_tempDir, "corrupt-place");
        Directory.CreateDirectory(placeDir);
        File.WriteAllText(Path.Combine(placeDir, "ratings.json"), "{ not valid json");

        Assert.Throws<StorageReadException>(() => _service.LoadRatings("corrupt-place"));
    }
}
