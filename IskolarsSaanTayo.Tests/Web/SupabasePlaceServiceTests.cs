using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using IskolarsSaanTayo.Constants;
using IskolarsSaanTayo.Web.Services.Auth;
using IskolarsSaanTayo.Web.Services.Map;
using IskolarsSaanTayo.Web.Services.Places;
using Xunit;

namespace IskolarsSaanTayo.Tests.Web;

public class SupabasePlaceServiceTests
{
    private const string BaseUrl = "https://example.supabase.co";
    private const string AnonKey = "test-anon-key";
    private const string RankingsPath = "/rest/v1/place_rankings_view?select=*&order=name.asc";
    private const string FoodPlaceId = "11111111-1111-1111-1111-111111111111";
    private const string StudyPlaceId = "22222222-2222-2222-2222-222222222222";

    // Mirrors a PostgREST `select=*` response: view columns plus the aggregate
    // rating columns, with extra columns the DTO must ignore.
    private const string ValidRowsJson = """
        [
          {
            "id": "11111111-1111-1111-1111-111111111111",
            "name": "Lutong Bahay",
            "category": "Food Trip",
            "description": "Home-style meals behind the main gate",
            "photo_url": "https://example.com/lutong-bahay.jpg",
            "budget": "Petsa de Peligro (₱1–100)",
            "venue_type": "Open Air",
            "has_wifi": false,
            "has_charging": true,
            "accepts_cash": true,
            "accepts_online_payment": false,
            "latitude": 14.5981,
            "longitude": 121.0112,
            "address": "Sta. Mesa, Manila",
            "created_by": null,
            "created_at": "2026-01-01T00:00:00+00:00",
            "updated_at": "2026-01-01T00:00:00+00:00",
            "average_rating": 4.5,
            "review_count": 12
          },
          {
            "id": "22222222-2222-2222-2222-222222222222",
            "name": "Quiet Corner",
            "category": "Study Nook",
            "description": "Air-conditioned study space",
            "photo_url": "",
            "budget": "Treat Yourself (₱150+)",
            "venue_type": "Air-Conditioned",
            "has_wifi": true,
            "has_charging": true,
            "accepts_cash": false,
            "accepts_online_payment": true,
            "latitude": 14.5969,
            "longitude": 121.0098,
            "address": "Anonas, Sta. Mesa",
            "average_rating": 0,
            "review_count": 0
          }
        ]
        """;

    [Fact]
    public void IsConfigured_MirrorsSupabaseOptions()
    {
        Assert.False(CreateService(configured: false).Service.IsConfigured);
        Assert.True(CreateService().Service.IsConfigured);
    }

    [Fact]
    public async Task GetPlacesAsync_WhenNotConfigured_ReturnsNotConfiguredWithoutHttpRequest()
    {
        (SupabasePlaceService service, StubHttpMessageHandler handler) = CreateService(configured: false);

        PlaceLoadResult result = await service.GetPlacesAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(PlaceLoadFailureReason.NotConfigured, result.FailureReason);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
        Assert.Empty(result.Places);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task GetPlacesAsync_WithValidRows_MapsSnakeCaseColumnsIntoPlaceSummaries()
    {
        (SupabasePlaceService service, StubHttpMessageHandler _) = CreateServiceWithResponse(HttpStatusCode.OK, ValidRowsJson);

        PlaceLoadResult result = await service.GetPlacesAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(PlaceLoadFailureReason.None, result.FailureReason);
        Assert.Equal(string.Empty, result.ErrorMessage);
        Assert.Equal(2, result.Places.Count);

        PlaceSummary food = result.Places[0];
        Assert.Equal(FoodPlaceId, food.PlaceId);
        Assert.Equal("Lutong Bahay", food.Name);
        Assert.Equal("Food Trip", food.Category);
        Assert.Equal("https://example.com/lutong-bahay.jpg", food.PhotoUrl);
        Assert.Equal("Petsa de Peligro (₱1–100)", food.Budget);
        Assert.Equal("Open Air", food.VenueType);
        Assert.False(food.HasWifi);
        Assert.True(food.HasCharging);
        Assert.True(food.AcceptsCash);
        Assert.False(food.AcceptsOnlinePayment);
        Assert.Equal(14.5981, food.Latitude);
        Assert.Equal(121.0112, food.Longitude);
        Assert.Equal("Sta. Mesa, Manila", food.Address);
        Assert.Equal(4.5, food.AverageRating);
        Assert.Equal(12, food.ReviewCount);
        Assert.True(food.HasValidCoordinates);

        PlaceSummary study = result.Places[1];
        Assert.Equal(StudyPlaceId, study.PlaceId);
        Assert.Equal("Study Nook", study.Category);
        Assert.True(study.HasWifi);
        Assert.True(study.AcceptsOnlinePayment);
        Assert.Equal(0.0, study.AverageRating);
        Assert.Equal(0, study.ReviewCount);
    }

    [Fact]
    public async Task GetPlacesAsync_RequestsRankingsViewOrderedByNameWithSupabaseHeaders()
    {
        (SupabasePlaceService service, StubHttpMessageHandler handler) = CreateServiceWithResponse(HttpStatusCode.OK, ValidRowsJson);

        await service.GetPlacesAsync();

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"{BaseUrl}{RankingsPath}", request.RequestUri?.AbsoluteUri);
        Assert.True(request.Headers.TryGetValues("apikey", out IEnumerable<string>? apiKeys));
        Assert.Equal(AnonKey, Assert.Single(apiKeys!));
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        Assert.Equal(AnonKey, request.Headers.Authorization?.Parameter);
        Assert.Contains("application/json", request.Headers.Accept.ToString(), StringComparison.Ordinal);
        Assert.Null(request.Content);
    }

    [Fact]
    public async Task GetPlacesAsync_WhenRequestFailsToConnect_ReturnsNetworkError()
    {
        (SupabasePlaceService service, StubHttpMessageHandler _) = CreateService(
            _ => throw new HttpRequestException("Simulated offline"));

        PlaceLoadResult result = await service.GetPlacesAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(PlaceLoadFailureReason.NetworkError, result.FailureReason);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
        Assert.Empty(result.Places);
    }

    [Fact]
    public async Task GetPlacesAsync_WhenRequestTimesOut_ReturnsTimeout()
    {
        (SupabasePlaceService service, StubHttpMessageHandler _) = CreateService(
            _ => throw new TaskCanceledException("Simulated HttpClient timeout"));

        PlaceLoadResult result = await service.GetPlacesAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(PlaceLoadFailureReason.Timeout, result.FailureReason);
        Assert.Empty(result.Places);
    }

    [Fact]
    public async Task GetPlacesAsync_WhenCallerCancels_PropagatesCancellationInsteadOfTimeoutResult()
    {
        (SupabasePlaceService service, StubHttpMessageHandler _) = CreateService(
            _ => throw new TaskCanceledException("Simulated caller cancellation"));
        using CancellationTokenSource cts = new();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetPlacesAsync(cts.Token));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetPlacesAsync_WhenServerReturnsNonSuccessStatus_ReturnsServerError(HttpStatusCode status)
    {
        (SupabasePlaceService service, StubHttpMessageHandler _) = CreateServiceWithResponse(status, "{\"message\":\"error\"}");

        PlaceLoadResult result = await service.GetPlacesAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(PlaceLoadFailureReason.ServerError, result.FailureReason);
        Assert.Contains(((int)status).ToString(), result.ErrorMessage, StringComparison.Ordinal);
        Assert.Empty(result.Places);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[{\"id\":\"abc\",\"average_rating\":\"high\"}]")]
    public async Task GetPlacesAsync_WhenPayloadIsNotDeserializable_ReturnsServerError(string payload)
    {
        (SupabasePlaceService service, StubHttpMessageHandler _) = CreateServiceWithResponse(HttpStatusCode.OK, payload);

        PlaceLoadResult result = await service.GetPlacesAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(PlaceLoadFailureReason.ServerError, result.FailureReason);
        Assert.Empty(result.Places);
    }

    [Fact]
    public async Task GetPlacesAsync_WhenRowHasNullOrMissingValues_SkipsIdlessRowsAndCoalescesTheRest()
    {
        const string payload = """
            [
              { "id": "", "name": "Ignored" },
              { "id": " 33333333-3333-3333-3333-333333333333 ", "name": "Sparse Row", "average_rating": null, "review_count": null },
              { "id": "44444444-4444-4444-4444-444444444444", "name": "Outlier", "latitude": 999, "longitude": 121, "average_rating": -1, "review_count": -5 }
            ]
            """;
        (SupabasePlaceService service, StubHttpMessageHandler _) = CreateServiceWithResponse(HttpStatusCode.OK, payload);

        PlaceLoadResult result = await service.GetPlacesAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Places.Count);

        PlaceSummary sparse = result.Places[0];
        Assert.Equal("33333333-3333-3333-3333-333333333333", sparse.PlaceId);
        Assert.Equal(string.Empty, sparse.Category);
        Assert.Equal(string.Empty, sparse.Address);
        Assert.False(sparse.HasWifi);
        Assert.Null(sparse.Latitude);
        Assert.Null(sparse.Longitude);
        Assert.False(sparse.HasValidCoordinates);
        Assert.Equal(0.0, sparse.AverageRating);
        Assert.Equal(0, sparse.ReviewCount);

        PlaceSummary outlier = result.Places[1];
        Assert.Equal(999.0, outlier.Latitude);
        Assert.False(outlier.HasValidCoordinates);
        Assert.Equal(0.0, outlier.AverageRating);
        Assert.Equal(0, outlier.ReviewCount);
    }

    [Fact]
    public async Task GetPlacesAsync_WhenResponseIsEmptyArray_ReturnsSuccessWithNoPlaces()
    {
        (SupabasePlaceService service, StubHttpMessageHandler _) = CreateServiceWithResponse(HttpStatusCode.OK, "[]");

        PlaceLoadResult result = await service.GetPlacesAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Places);
    }

    [Fact]
    public async Task GetPlacesAsync_WithTrailingSlashInUrl_DoesNotDoubleTheSeparator()
    {
        (SupabasePlaceService service, StubHttpMessageHandler handler) = CreateServiceWithResponse(
            HttpStatusCode.OK,
            ValidRowsJson,
            url: $"{BaseUrl}/");

        await service.GetPlacesAsync();

        Assert.Equal($"{BaseUrl}{RankingsPath}", Assert.Single(handler.Requests).RequestUri?.AbsoluteUri);
    }

    private static (SupabasePlaceService Service, StubHttpMessageHandler Handler) CreateService(
        Func<HttpRequestMessage, HttpResponseMessage>? responder = null,
        bool configured = true,
        string url = BaseUrl)
    {
        StubHttpMessageHandler handler = new(responder ?? (_ => JsonResponse(HttpStatusCode.OK, "[]")));
        HttpClient httpClient = new(handler);
        SupabaseOptions options = configured
            ? new SupabaseOptions { Url = url, AnonKey = AnonKey }
            : new SupabaseOptions();
        return (new SupabasePlaceService(httpClient, options), handler);
    }

    private static (SupabasePlaceService Service, StubHttpMessageHandler Handler) CreateServiceWithResponse(
        HttpStatusCode status,
        string json,
        string url = BaseUrl) =>
        CreateService(_ => JsonResponse(status, json), url: url);

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(responder(request));
        }
    }
}

public class GoogleMapsOptionsTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void IsConfigured_IsFalse_WhenApiKeyIsBlank(string apiKey)
    {
        Assert.False(new GoogleMapsOptions { ApiKey = apiKey }.IsConfigured);
    }

    [Fact]
    public void IsConfigured_IsTrue_WhenApiKeyIsPresent()
    {
        Assert.True(new GoogleMapsOptions { ApiKey = "test-key" }.IsConfigured);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void EffectiveMapId_FallsBackToDemoMapId_WhenMapIdIsBlank(string? mapId)
    {
        Assert.Equal("DEMO_MAP_ID", new GoogleMapsOptions { MapId = mapId! }.EffectiveMapId);
        Assert.Equal("DEMO_MAP_ID", new GoogleMapsOptions().EffectiveMapId);
    }

    [Fact]
    public void EffectiveMapId_ReturnsTrimmedConfiguredMapId()
    {
        Assert.Equal("my-map-id", new GoogleMapsOptions { MapId = "  my-map-id  " }.EffectiveMapId);
    }
}

public class PlaceFilterHelperTests
{
    private static readonly IReadOnlyList<PlaceSummary> Places =
    [
        CreatePlace("1", "Lutong Bahay", "Food Trip", "Sta. Mesa, Manila", "Home-style meals"),
        CreatePlace("2", "Quiet Corner", "Study Nook", "Anonas, Sta. Mesa", "Air-conditioned study space"),
        CreatePlace("3", "Rooftop Hangout", "Chill & Fun", "Recto Avenue", "Sunset views and board games"),
        CreatePlace("4", "Street Eats", "food trip", "Lepanto Street", "Late-night snacks")
    ];

    [Fact]
    public void Filter_WithNoCriteria_ReturnsEveryPlaceUnchanged()
    {
        Assert.Same(Places, PlaceFilterHelper.Filter(Places, null, null));
        Assert.Same(Places, PlaceFilterHelper.Filter(Places, string.Empty, string.Empty));
    }

    [Theory]
    [InlineData("All")]
    [InlineData("all")]
    [InlineData("  ALL  ")]
    public void Filter_WithAllCategory_ReturnsEveryPlace(string selectedCategory)
    {
        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.Filter(Places, null, selectedCategory);

        Assert.Equal(4, result.Count);
    }

    [Theory]
    [InlineData("Study Nook")]
    [InlineData("study nook")]
    [InlineData("STUDY NOOK")]
    public void Filter_WithSpecificCategory_ReturnsOnlyThatCategoryCaseInsensitively(string selectedCategory)
    {
        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.Filter(Places, null, selectedCategory);

        PlaceSummary place = Assert.Single(result);
        Assert.Equal("Quiet Corner", place.Name);
    }

    [Fact]
    public void Filter_WithFoodTripCategory_MatchesCategoryVariantsInData()
    {
        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.Filter(Places, null, "Food Trip");

        Assert.Equal(2, result.Count);
        Assert.All(result, place => Assert.Equal("Food Trip", place.Category, StringComparer.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("lutong", "1")]
    [InlineData("LUTONG BAHAY", "1")]
    [InlineData("sta. mesa", "1")]
    [InlineData("home-style", "1")]
    [InlineData("conditioned", "2")]
    [InlineData("anonas", "2")]
    public void Filter_WithSearchQuery_MatchesNameAddressAndDescriptionCaseInsensitively(string query, string expectedPlaceId)
    {
        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.Filter(Places, query, null);

        Assert.Contains(result, place => place.PlaceId == expectedPlaceId);
    }

    [Theory]
    [InlineData("study nook", "2")]
    [InlineData("Petsa de Peligro", "1")]
    [InlineData("Open Air", "1")]
    public void Filter_WithSearchQuery_MatchesCategoryBudgetAndVenueType(string query, string expectedPlaceId)
    {
        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.Filter(Places, query, null);

        Assert.Contains(result, place => place.PlaceId == expectedPlaceId);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Filter_WithWhitespaceOnlySearch_IgnoresTheSearch(string query)
    {
        Assert.Equal(4, PlaceFilterHelper.Filter(Places, query, "All").Count);
    }

    [Fact]
    public void Filter_WithCategoryAndSearch_RequiresBothToMatch()
    {
        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.Filter(Places, "snacks", "FOOD TRIP");

        PlaceSummary place = Assert.Single(result);
        Assert.Equal("Street Eats", place.Name);
    }

    [Theory]
    [InlineData("nonexistent place")]
    [InlineData("zzz")]
    public void Filter_WithNoMatches_ReturnsEmptyList(string query)
    {
        Assert.Empty(PlaceFilterHelper.Filter(Places, query, null));
        Assert.Empty(PlaceFilterHelper.Filter(Places, query, "Chill & Fun"));
    }

    [Fact]
    public void Filter_WithUnknownCategory_ReturnsEmptyList()
    {
        Assert.Empty(PlaceFilterHelper.Filter(Places, null, "Mystery"));
    }

    [Fact]
    public void Filter_WithEmptyPlaceList_ReturnsEmptyList()
    {
        Assert.Empty(PlaceFilterHelper.Filter([], "search", "Food Trip"));
    }

    [Theory]
    [InlineData("Petsa de Peligro (₱1–100)", "1")]
    [InlineData("sakto lang (₱100–150)", "2")]
    [InlineData("TREAT YOURSELF (₱150+)", "3")]
    public void FilterAndSort_WithBudget_MatchesBudgetCaseInsensitively(string budget, string expectedPlaceId)
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("1", "Lutong Bahay", budget: "Petsa de Peligro (₱1–100)"),
            CreateDetailedPlace("2", "Quiet Corner", budget: "Sakto Lang (₱100–150)"),
            CreateDetailedPlace("3", "Rooftop Hangout", budget: "Treat Yourself (₱150+)")
        ];

        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { Budget = budget });

        PlaceSummary place = Assert.Single(result);
        Assert.Equal(expectedPlaceId, place.PlaceId);
    }

    [Theory]
    [InlineData("All")]
    [InlineData("all")]
    [InlineData("   ")]
    [InlineData("")]
    [InlineData(null)]
    public void FilterAndSort_WithAllOrBlankBudget_DoesNotFilterBudget(string? budget)
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("1", "Lutong Bahay", budget: "Petsa de Peligro (₱1–100)"),
            CreateDetailedPlace("2", "Quiet Corner", budget: "Sakto Lang (₱100–150)"),
            CreateDetailedPlace("3", "Rooftop Hangout", budget: "Treat Yourself (₱150+)")
        ];

        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { Budget = budget });

        Assert.Equal(3, result.Count);
    }

    [Theory]
    [InlineData("Air-Conditioned", "2")]
    [InlineData("open air", "1")]
    public void FilterAndSort_WithVenueType_MatchesVenueCaseInsensitively(string venueType, string expectedPlaceId)
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("1", "Lutong Bahay", venueType: "Open Air"),
            CreateDetailedPlace("2", "Quiet Corner", venueType: "Air-Conditioned")
        ];

        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { VenueType = venueType });

        PlaceSummary place = Assert.Single(result);
        Assert.Equal(expectedPlaceId, place.PlaceId);
    }

    [Theory]
    [InlineData("All")]
    [InlineData(" ")]
    [InlineData(null)]
    public void FilterAndSort_WithAllOrBlankVenueType_DoesNotFilterVenue(string? venueType)
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("1", "Lutong Bahay", venueType: "Open Air"),
            CreateDetailedPlace("2", "Quiet Corner", venueType: "Air-Conditioned")
        ];

        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { VenueType = venueType });

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void FilterAndSort_WithFeatureRequirements_FiltersByEachBoolean()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("1", "Both", hasWifi: true, hasCharging: true, acceptsCash: true, acceptsOnlinePayment: true),
            CreateDetailedPlace("2", "WifiOnly", hasWifi: true, hasCharging: false, acceptsCash: true, acceptsOnlinePayment: false),
            CreateDetailedPlace("3", "ChargingOnly", hasWifi: false, hasCharging: true, acceptsCash: false, acceptsOnlinePayment: true),
            CreateDetailedPlace("4", "Neither", hasWifi: false, hasCharging: false, acceptsCash: false, acceptsOnlinePayment: false)
        ];

        Assert.Equal(
            ["1", "2"],
            PlaceFilterHelper.FilterAndSort(places, new PlaceFilterCriteria { RequireWifi = true }).Select(place => place.PlaceId));
        Assert.Equal(
            ["1", "3"],
            PlaceFilterHelper.FilterAndSort(places, new PlaceFilterCriteria { RequireCharging = true }).Select(place => place.PlaceId));
        Assert.Equal(
            ["1", "2"],
            PlaceFilterHelper.FilterAndSort(places, new PlaceFilterCriteria { RequireCash = true }).Select(place => place.PlaceId));
        Assert.Equal(
            ["1", "3"],
            PlaceFilterHelper.FilterAndSort(places, new PlaceFilterCriteria { RequireOnlinePayment = true }).Select(place => place.PlaceId));
        Assert.Equal(
            ["1"],
            PlaceFilterHelper.FilterAndSort(
                places,
                new PlaceFilterCriteria { RequireWifi = true, RequireCharging = true, RequireCash = true, RequireOnlinePayment = true })
                .Select(place => place.PlaceId));
    }

    [Fact]
    public void FilterAndSort_WithSavedOnly_MatchesSavedPlaceIds()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("1", "Alpha"),
            CreateDetailedPlace("2", "Beta"),
            CreateDetailedPlace("3", "Gamma")
        ];
        HashSet<string> savedIds = new(StringComparer.Ordinal) { "3", "1" };

        IReadOnlyList<PlaceSummary> savedOnly = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { SavedOnly = true, SavedPlaceIds = savedIds });

        Assert.Equal(["1", "3"], savedOnly.Select(place => place.PlaceId));

        IReadOnlyList<PlaceSummary> withoutSavedIds = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { SavedOnly = true, SavedPlaceIds = null });
        Assert.Empty(withoutSavedIds);

        IReadOnlyList<PlaceSummary> notSavedOnly = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { SavedOnly = false, SavedPlaceIds = savedIds });
        Assert.Equal(3, notSavedOnly.Count);
    }

    [Fact]
    public void FilterAndSort_AppliesSearchCategoryAndAdvancedFiltersTogether()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("1", "Study Hub", category: "Study Nook", budget: "Sakto Lang (₱100–150)", hasWifi: true),
            CreateDetailedPlace("2", "Study Hub 2", category: "Study Nook", budget: "Treat Yourself (₱150+)", hasWifi: true),
            CreateDetailedPlace("3", "Study Cafe", category: "Food Trip", budget: "Sakto Lang (₱100–150)", hasWifi: true),
            CreateDetailedPlace("4", "Quiet Hub", category: "Study Nook", budget: "Sakto Lang (₱100–150)", hasWifi: false)
        ];

        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria
            {
                SearchQuery = "hub",
                Category = "Study Nook",
                Budget = "Sakto Lang (₱100–150)",
                RequireWifi = true
            });

        PlaceSummary place = Assert.Single(result);
        Assert.Equal("1", place.PlaceId);
    }

    [Fact]
    public void FilterAndSort_NameAsc_SortsCaseInsensitivelyThenByPlaceId()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("3", "beta"),
            CreateDetailedPlace("2", "Same"),
            CreateDetailedPlace("1", "same"),
            CreateDetailedPlace("4", "Alpha")
        ];

        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { SortBy = PlaceSortOption.NameAsc });

        Assert.Equal(["4", "3", "1", "2"], result.Select(place => place.PlaceId));
    }

    [Fact]
    public void FilterAndSort_HighestRated_SortsByAverageThenReviewCountThenName()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("3", "Charlie", averageRating: 3.0, reviewCount: 5),
            CreateDetailedPlace("2", "Bravo", averageRating: 4.5, reviewCount: 1),
            CreateDetailedPlace("1", "Alpha", averageRating: 4.5, reviewCount: 2)
        ];

        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { SortBy = PlaceSortOption.HighestRated });

        Assert.Equal(["1", "2", "3"], result.Select(place => place.PlaceId));
    }

    [Fact]
    public void FilterAndSort_MostReviewed_SortsByReviewCountThenAverageThenName()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("3", "Charlie", averageRating: 5.0, reviewCount: 2),
            CreateDetailedPlace("2", "Bravo", averageRating: 4.0, reviewCount: 5),
            CreateDetailedPlace("1", "Alpha", averageRating: 3.0, reviewCount: 5)
        ];

        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { SortBy = PlaceSortOption.MostReviewed });

        Assert.Equal(["2", "1", "3"], result.Select(place => place.PlaceId));
    }

    [Fact]
    public void FilterAndSort_NearestToPup_SortsValidCoordinatesByDistanceAndPlacesInvalidLast()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("4", "Aaa Missing", latitude: null, longitude: null),
            CreateDetailedPlace("3", "Far", latitude: 14.6075, longitude: 121.0107),
            CreateDetailedPlace("2", "Near", latitude: 14.5984, longitude: 121.0107),
            CreateDetailedPlace("1", "Campus", latitude: PlaceConstants.PupMainCampusLatitude, longitude: PlaceConstants.PupMainCampusLongitude),
            CreateDetailedPlace("5", "Invalid", latitude: 999, longitude: 121.0107)
        ];

        IReadOnlyList<PlaceSummary> result = PlaceFilterHelper.FilterAndSort(
            places,
            new PlaceFilterCriteria { SortBy = PlaceSortOption.NearestToPup });

        Assert.Equal(["1", "2", "3", "4", "5"], result.Select(place => place.PlaceId));
    }

    [Fact]
    public void PlaceRankingsHelper_Build_ExcludesUnratedPlaces()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("1", "Unrated Zero", averageRating: 5.0, reviewCount: 0),
            CreateDetailedPlace("2", "Unrated Negative", averageRating: 4.0, reviewCount: -1),
            CreateDetailedPlace("3", "Rated", averageRating: 4.2, reviewCount: 3)
        ];

        PlaceRankingsResult result = PlaceRankingsHelper.Build(places);

        Assert.Single(result.RankedPlaces);
        Assert.Equal("3", result.RankedPlaces[0].PlaceId);
    }

    [Fact]
    public void PlaceRankingsHelper_Build_SortsDeterministicallyByRatingReviewsNameAndId()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("b", "Same Name", averageRating: 4.5, reviewCount: 4),
            CreateDetailedPlace("a", "Same Name", averageRating: 4.5, reviewCount: 4),
            CreateDetailedPlace("3", "Zulu", averageRating: 4.5, reviewCount: 4),
            CreateDetailedPlace("2", "Alpha", averageRating: 4.5, reviewCount: 8),
            CreateDetailedPlace("1", "Best", averageRating: 4.9, reviewCount: 2),
            CreateDetailedPlace("0", "Lower", averageRating: 3.8, reviewCount: 10)
        ];

        PlaceRankingsResult result = PlaceRankingsHelper.Build(places);

        Assert.Equal(["1", "2", "a", "b", "3", "0"], result.RankedPlaces.Select(p => p.PlaceId));
    }

    [Fact]
    public void PlaceRankingsHelper_Build_FiltersCategoryCaseInsensitively()
    {
        IReadOnlyList<PlaceSummary> places =
        [
            CreateDetailedPlace("1", "Kape", category: "Study Nook", averageRating: 4.8, reviewCount: 5),
            CreateDetailedPlace("2", "Sisig", category: "Food Trip", averageRating: 4.9, reviewCount: 10),
            CreateDetailedPlace("3", "Tambayan", category: "Chill & Fun", averageRating: 4.7, reviewCount: 3)
        ];

        PlaceRankingsResult all = PlaceRankingsHelper.Build(places, "All");
        PlaceRankingsResult study = PlaceRankingsHelper.Build(places, "study nook");

        Assert.Equal(3, all.RankedPlaces.Count);
        Assert.Single(study.RankedPlaces);
        Assert.Equal("1", study.RankedPlaces[0].PlaceId);
        Assert.Equal(1, study.Stats.TotalRanked);
        Assert.Equal(5, study.Stats.TotalReviews);
        Assert.Equal(4.8, study.Stats.AverageRating);
    }

    [Fact]
    public void PlaceRankingsHelper_Build_ComputesEmptyAndNonEmptyStats()
    {
        PlaceRankingsResult empty = PlaceRankingsHelper.Build(
            [CreateDetailedPlace("0", "Unrated", averageRating: 5.0, reviewCount: 0)]);

        Assert.Empty(empty.RankedPlaces);
        Assert.Equal(0, empty.Stats.TotalRanked);
        Assert.Equal(0, empty.Stats.TotalReviews);
        Assert.Equal(0.0, empty.Stats.AverageRating);

        PlaceRankingsResult populated = PlaceRankingsHelper.Build(
            [
                CreateDetailedPlace("1", "One", averageRating: 4.5, reviewCount: 4),
                CreateDetailedPlace("2", "Two", averageRating: 4.0, reviewCount: 6),
                CreateDetailedPlace("3", "Three", averageRating: 5.0, reviewCount: 2)
            ]);

        Assert.Equal(3, populated.Stats.TotalRanked);
        Assert.Equal(12, populated.Stats.TotalReviews);
        Assert.Equal(4.5, populated.Stats.AverageRating);
    }

    private static PlaceSummary CreatePlace(string id, string name, string category, string address, string description) => new()
    {
        PlaceId = id,
        Name = name,
        Category = category,
        Address = address,
        Description = description,
        Budget = "Petsa de Peligro (₱1–100)",
        VenueType = "Open Air"
    };

    private static PlaceSummary CreateDetailedPlace(
        string id,
        string name,
        string category = "Food Trip",
        string budget = "Petsa de Peligro (₱1–100)",
        string venueType = "Open Air",
        bool hasWifi = false,
        bool hasCharging = false,
        bool acceptsCash = false,
        bool acceptsOnlinePayment = false,
        double? latitude = null,
        double? longitude = null,
        double averageRating = 0.0,
        int reviewCount = 0) => new()
    {
        PlaceId = id,
        Name = name,
        Category = category,
        Address = "Sta. Mesa, Manila",
        Description = "Student-friendly place",
        Budget = budget,
        VenueType = venueType,
        HasWifi = hasWifi,
        HasCharging = hasCharging,
        AcceptsCash = acceptsCash,
        AcceptsOnlinePayment = acceptsOnlinePayment,
        Latitude = latitude,
        Longitude = longitude,
        AverageRating = averageRating,
        ReviewCount = reviewCount
    };
}
