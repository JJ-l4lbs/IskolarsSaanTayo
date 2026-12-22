using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using IskolarsSaanTayo.Constants;
using IskolarsSaanTayo.Web.Services.Admin;
using IskolarsSaanTayo.Web.Services.Auth;
using IskolarsSaanTayo.Web.Services.Places;
using Xunit;

namespace IskolarsSaanTayo.Tests.Web;

public class SupabaseAdminPlaceServiceTests
{
    private const string BaseUrl = "https://example.supabase.co";
    private const string AnonKey = "test-anon-key";
    private const string AdminUserId = "admin-user-1";
    private const string AccessToken = "admin-access-token";
    private const string PlaceId = "11111111-1111-1111-1111-111111111111";

    private const string ReturnedPlaceJson = """
        [
          {
            "id": "11111111-1111-1111-1111-111111111111",
            "name": "Lagoon Study Hub",
            "category": "Study Nook",
            "description": "Quiet seats near the lagoon.",
            "photo_url": "https://example.supabase.co/storage/v1/object/public/place-images/places/abc.jpg",
            "budget": "Petsa de Peligro (₱1–100)",
            "venue_type": "Air-Conditioned",
            "has_wifi": true,
            "has_charging": true,
            "accepts_cash": true,
            "accepts_online_payment": true,
            "latitude": 14.5975,
            "longitude": 121.0107,
            "address": "Anonas St., Sta. Mesa, Manila"
          }
        ]
        """;

    [Fact]
    public void Validate_ValidRequest_NormalizesAndSucceeds()
    {
        PlaceUpsertRequest input = CreateValidRequest() with
        {
            Name = "  Lagoon Study Hub  ",
            Category = "study nook",
            Description = "  Quiet spot  ",
            Address = "  Teresa St.  ",
            PhotoUrl = "  https://example.com/photo.jpg  "
        };

        (bool isValid, string errorMessage, PlaceUpsertRequest normalized) = PlaceUpsertValidator.Validate(input);

        Assert.True(isValid);
        Assert.Equal(string.Empty, errorMessage);
        Assert.Equal("Lagoon Study Hub", normalized.Name);
        Assert.Equal("Study Nook", normalized.Category);
        Assert.Equal("Quiet spot", normalized.Description);
        Assert.Equal("Teresa St.", normalized.Address);
        Assert.Equal("https://example.com/photo.jpg", normalized.PhotoUrl);
    }

    [Fact]
    public void Validate_EmptyOrOverlongName_Fails()
    {
        (bool emptyValid, _, _) = PlaceUpsertValidator.Validate(CreateValidRequest() with { Name = "   " });
        (bool longValid, _, _) = PlaceUpsertValidator.Validate(
            CreateValidRequest() with { Name = new string('a', PlaceUpsertValidator.MaxNameLength + 1) });

        Assert.False(emptyValid);
        Assert.False(longValid);
    }

    [Theory]
    [InlineData("Invalid Category", "Petsa de Peligro (₱1–100)", "Air-Conditioned")]
    [InlineData("Study Nook", "Free", "Air-Conditioned")]
    [InlineData("Study Nook", "Petsa de Peligro (₱1–100)", "Rooftop")]
    public void Validate_InvalidCategoryBudgetOrVenueType_Fails(string category, string budget, string venueType)
    {
        PlaceUpsertRequest request = CreateValidRequest() with
        {
            Category = category,
            Budget = budget,
            VenueType = venueType
        };

        (bool isValid, _, _) = PlaceUpsertValidator.Validate(request);

        Assert.False(isValid);
    }

    [Theory]
    [InlineData("https://example.com/has space.jpg", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("https://example.com/image.png", true)]
    [InlineData("/images/local-spot.webp", true)]
    [InlineData("", true)]
    public void Validate_PhotoUrlRules_Enforced(string photoUrl, bool expectedValid)
    {
        (bool isValid, _, _) = PlaceUpsertValidator.Validate(CreateValidRequest() with { PhotoUrl = photoUrl });

        Assert.Equal(expectedValid, isValid);
    }

    [Fact]
    public void Validate_MissingOrOutOfBoundsCoordinates_Fails()
    {
        (bool missingLat, _, _) = PlaceUpsertValidator.Validate(CreateValidRequest() with { Latitude = null });
        (bool missingLng, _, _) = PlaceUpsertValidator.Validate(CreateValidRequest() with { Longitude = null });
        (bool outOfBounds, _, _) = PlaceUpsertValidator.Validate(CreateValidRequest() with { Latitude = 91.0 });

        Assert.False(missingLat);
        Assert.False(missingLng);
        Assert.False(outOfBounds);
    }

    [Fact]
    public void Validate_OutsideAndBoundary1KmRadius_Enforced()
    {
        // ~1.5 km north of PUP Main Campus
        (bool outsideValid, string outsideError, _) = PlaceUpsertValidator.Validate(
            CreateValidRequest() with { Latitude = 14.6110, Longitude = 121.0107 });

        // ~890 m north of PUP Main Campus (within 1000 m)
        (bool insideValid, _, _) = PlaceUpsertValidator.Validate(
            CreateValidRequest() with { Latitude = 14.6055, Longitude = 121.0107 });

        Assert.False(outsideValid);
        Assert.Contains("1000 m", outsideError);
        Assert.True(insideValid);
    }

    [Fact]
    public void IsConfigured_MirrorsSupabaseOptions()
    {
        Assert.False(CreateService(configured: false).Service.IsConfigured);
        Assert.True(CreateService().Service.IsConfigured);
    }

    [Fact]
    public async Task CreatePlaceAsync_AdminSession_PostsWithCreatedByAndMapsPlaceSummary()
    {
        (SupabaseAdminPlaceService service, StubHttpMessageHandler handler, _, _) =
            CreateService(HttpStatusCode.Created, ReturnedPlaceJson);

        AdminPlaceMutationResult result = await service.CreatePlaceAsync(CreateValidRequest());

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Place);
        Assert.Equal(PlaceId, result.Place!.PlaceId);
        Assert.Equal("Lagoon Study Hub", result.Place.Name);
        Assert.Equal(0.0, result.Place.AverageRating);
        Assert.Equal(0, result.Place.ReviewCount);

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"{BaseUrl}/rest/v1/places", request.RequestUri?.AbsoluteUri);
        Assert.Equal("return=representation", GetHeader(request, "Prefer"));
        Assert.Equal(AnonKey, GetHeader(request, "apikey"));
        Assert.Equal($"Bearer {AccessToken}", request.Headers.Authorization?.ToString());

        using JsonDocument doc = JsonDocument.Parse(handler.RequestBodies[0]!);
        Assert.Equal(AdminUserId, doc.RootElement.GetProperty("created_by").GetString());
        Assert.Equal("Lagoon Study Hub", doc.RootElement.GetProperty("name").GetString());
        Assert.Equal("Study Nook", doc.RootElement.GetProperty("category").GetString());
    }

    [Fact]
    public async Task CreatePlaceAsync_ValidationFailed_DoesNotIssueHttpRequest()
    {
        (SupabaseAdminPlaceService service, StubHttpMessageHandler handler, _, _) = CreateService();

        AdminPlaceMutationResult result = await service.CreatePlaceAsync(CreateValidRequest() with { Name = "" });

        Assert.False(result.IsSuccess);
        Assert.Equal(AdminPlaceFailureReason.ValidationFailed, result.FailureReason);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task CreatePlaceAsync_UnconfiguredOrAnonymousOrNonAdmin_ShortCircuitsWithoutHttpCall()
    {
        (SupabaseAdminPlaceService unconfigured, StubHttpMessageHandler h1, _, _) = CreateService(configured: false);
        AdminPlaceMutationResult r1 = await unconfigured.CreatePlaceAsync(CreateValidRequest());
        Assert.Equal(AdminPlaceFailureReason.NotConfigured, r1.FailureReason);
        Assert.Empty(h1.Requests);

        (SupabaseAdminPlaceService anon, StubHttpMessageHandler h2, _, _) = CreateService(session: null);
        AdminPlaceMutationResult r2 = await anon.CreatePlaceAsync(CreateValidRequest());
        Assert.Equal(AdminPlaceFailureReason.AuthRequired, r2.FailureReason);
        Assert.Empty(h2.Requests);

        (SupabaseAdminPlaceService nonAdmin, StubHttpMessageHandler h3, _, _) =
            CreateService(session: CreateSession(role: "user"));
        AdminPlaceMutationResult r3 = await nonAdmin.CreatePlaceAsync(CreateValidRequest());
        Assert.Equal(AdminPlaceFailureReason.Forbidden, r3.FailureReason);
        Assert.Empty(h3.Requests);
    }

    [Fact]
    public async Task CreatePlaceAsync_ExpiredSession_RefreshesTokenBeforePosting()
    {
        AuthSession expired = CreateSession(expiresAtUtc: DateTimeOffset.UtcNow.AddSeconds(-30));
        AuthSession refreshed = CreateSession(accessToken: "fresh-admin-token");
        FakeAuthService authService = new()
        {
            RefreshHandler = _ => Task.FromResult<AuthSession?>(refreshed)
        };

        (SupabaseAdminPlaceService service, StubHttpMessageHandler handler, _, _) =
            CreateService(HttpStatusCode.Created, ReturnedPlaceJson, session: expired, authService: authService);

        AdminPlaceMutationResult result = await service.CreatePlaceAsync(CreateValidRequest());

        Assert.True(result.IsSuccess);
        Assert.Equal(1, authService.RefreshCalls);
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal("Bearer fresh-admin-token", request.Headers.Authorization?.ToString());
    }

    [Fact]
    public async Task UpdatePlaceAsync_AdminSession_PatchesWithoutCreatedBy()
    {
        (SupabaseAdminPlaceService service, StubHttpMessageHandler handler, _, _) =
            CreateService(HttpStatusCode.OK, ReturnedPlaceJson);

        AdminPlaceMutationResult result = await service.UpdatePlaceAsync(PlaceId, CreateValidRequest());

        Assert.True(result.IsSuccess);
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Patch, request.Method);
        Assert.Equal($"{BaseUrl}/rest/v1/places?id=eq.{PlaceId}", request.RequestUri?.AbsoluteUri);
        Assert.Equal("return=representation", GetHeader(request, "Prefer"));

        using JsonDocument doc = JsonDocument.Parse(handler.RequestBodies[0]!);
        Assert.False(doc.RootElement.TryGetProperty("created_by", out _));
    }

    [Fact]
    public async Task UpdatePlaceAsync_EmptyArrayOrForbidden_ReturnsExpectedFailure()
    {
        (SupabaseAdminPlaceService notFoundService, _, _, _) = CreateService(HttpStatusCode.OK, "[]");
        AdminPlaceMutationResult notFound = await notFoundService.UpdatePlaceAsync(PlaceId, CreateValidRequest());
        Assert.Equal(AdminPlaceFailureReason.NotFound, notFound.FailureReason);

        (SupabaseAdminPlaceService forbiddenService, _, _, _) = CreateService(HttpStatusCode.Forbidden, "{}");
        AdminPlaceMutationResult forbidden = await forbiddenService.UpdatePlaceAsync(PlaceId, CreateValidRequest());
        Assert.Equal(AdminPlaceFailureReason.Forbidden, forbidden.FailureReason);
    }

    [Fact]
    public async Task DeletePlaceAsync_SuccessAndNotFound_HandledCorrectly()
    {
        (SupabaseAdminPlaceService okService, StubHttpMessageHandler handler, _, _) =
            CreateService(HttpStatusCode.OK, ReturnedPlaceJson);
        AdminPlaceDeleteResult okResult = await okService.DeletePlaceAsync(PlaceId);
        Assert.True(okResult.IsSuccess);
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal($"{BaseUrl}/rest/v1/places?id=eq.{PlaceId}", request.RequestUri?.AbsoluteUri);

        (SupabaseAdminPlaceService emptyService, _, _, _) = CreateService(HttpStatusCode.OK, "[]");
        AdminPlaceDeleteResult emptyResult = await emptyService.DeletePlaceAsync(PlaceId);
        Assert.False(emptyResult.IsSuccess);
        Assert.Equal(AdminPlaceFailureReason.NotFound, emptyResult.FailureReason);
    }

    [Fact]
    public async Task UploadPlaceImageAsync_ValidImage_UploadsAndReturnsPublicUrl()
    {
        (SupabaseAdminPlaceService service, StubHttpMessageHandler handler, _, _) =
            CreateService(HttpStatusCode.OK, "{\"Key\":\"place-images/places/test.png\"}");

        byte[] bytes = [137, 80, 78, 71, 13, 10, 26, 10];
        PlaceImageUploadResult result = await service.UploadPlaceImageAsync(bytes, "photo.png", "image/png");

        Assert.True(result.IsSuccess);
        Assert.StartsWith($"{BaseUrl}/storage/v1/object/public/place-images/places/", result.PublicUrl);
        Assert.EndsWith(".png", result.PublicUrl);

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.StartsWith($"{BaseUrl}/storage/v1/object/place-images/places/", request.RequestUri?.AbsoluteUri);
        Assert.Equal("true", GetHeader(request, "x-upsert"));
        Assert.Equal("image/png", request.Content?.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task UploadPlaceImageAsync_InvalidInputsOrNonAdmin_ShortCircuitsWithoutHttpCall()
    {
        (SupabaseAdminPlaceService service, StubHttpMessageHandler handler, _, _) = CreateService();

        PlaceImageUploadResult emptyResult = await service.UploadPlaceImageAsync([], "empty.jpg", "image/jpeg");
        Assert.Equal(AdminPlaceFailureReason.ValidationFailed, emptyResult.FailureReason);

        byte[] oversized = new byte[SupabaseAdminPlaceService.MaxImageSizeBytes + 1];
        PlaceImageUploadResult largeResult = await service.UploadPlaceImageAsync(oversized, "big.jpg", "image/jpeg");
        Assert.Equal(AdminPlaceFailureReason.FileTooLarge, largeResult.FailureReason);

        PlaceImageUploadResult gifResult = await service.UploadPlaceImageAsync([1, 2, 3], "anim.gif", "image/gif");
        Assert.Equal(AdminPlaceFailureReason.UnsupportedFileType, gifResult.FailureReason);

        Assert.Empty(handler.Requests);

        (SupabaseAdminPlaceService nonAdmin, StubHttpMessageHandler nonAdminHandler, _, _) =
            CreateService(session: CreateSession(role: "user"));
        PlaceImageUploadResult forbiddenResult = await nonAdmin.UploadPlaceImageAsync([1, 2, 3], "ok.webp", "image/webp");
        Assert.Equal(AdminPlaceFailureReason.Forbidden, forbiddenResult.FailureReason);
        Assert.Empty(nonAdminHandler.Requests);
    }

    private static PlaceUpsertRequest CreateValidRequest() => new()
    {
        Name = "Lagoon Study Hub",
        Category = PlaceConstants.Categories[1],
        Description = "Quiet seats near the lagoon.",
        PhotoUrl = string.Empty,
        Budget = PlaceConstants.Budgets[0],
        VenueType = PlaceConstants.VenueTypes[0],
        HasWifi = true,
        HasCharging = true,
        AcceptsCash = true,
        AcceptsOnlinePayment = true,
        Latitude = PlaceConstants.PupMainCampusLatitude,
        Longitude = PlaceConstants.PupMainCampusLongitude,
        Address = "Anonas St., Sta. Mesa, Manila"
    };

    private static (
        SupabaseAdminPlaceService Service,
        StubHttpMessageHandler Handler,
        InMemorySessionStorage Storage,
        FakeAuthService AuthService)
        CreateService(
            HttpStatusCode status = HttpStatusCode.OK,
            string json = "[]",
            bool configured = true,
            AuthSession? session = null,
            FakeAuthService? authService = null,
            bool useDefaultSession = true)
    {
        StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

        SupabaseOptions options = configured
            ? new SupabaseOptions { Url = BaseUrl, AnonKey = AnonKey }
            : new SupabaseOptions();

        InMemorySessionStorage storage = new()
        {
            Session = session is null && useDefaultSession ? CreateSession() : session
        };

        FakeAuthService fakeAuth = authService ?? new FakeAuthService();
        HttpClient httpClient = new(handler);
        SupabaseAdminPlaceService service = new(httpClient, options, storage, fakeAuth);
        return (service, handler, storage, fakeAuth);
    }

    private static (
        SupabaseAdminPlaceService Service,
        StubHttpMessageHandler Handler,
        InMemorySessionStorage Storage,
        FakeAuthService AuthService)
        CreateService(AuthSession? session) =>
            CreateService(HttpStatusCode.OK, "[]", configured: true, session: session, useDefaultSession: false);

    private static AuthSession CreateSession(
        string role = "admin",
        string accessToken = AccessToken,
        DateTimeOffset? expiresAtUtc = null) => new()
    {
        UserId = AdminUserId,
        Username = "admin",
        DisplayName = "Admin Iskolar",
        Email = "admin@pup.edu.ph",
        Role = role,
        AccessToken = accessToken,
        RefreshToken = "refresh-token-1",
        ExpiresAtUtc = expiresAtUtc ?? DateTimeOffset.UtcNow.AddHours(1)
    };

    private static string? GetHeader(HttpRequestMessage request, string name) =>
        request.Headers.TryGetValues(name, out IEnumerable<string>? values) ? values.FirstOrDefault() : null;

    private sealed class InMemorySessionStorage : ISessionStorage
    {
        public AuthSession? Session { get; set; }

        public Task<AuthSession?> GetSessionAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Session);

        public Task SetSessionAsync(AuthSession session, CancellationToken cancellationToken = default)
        {
            Session = session;
            return Task.CompletedTask;
        }

        public Task ClearSessionAsync(CancellationToken cancellationToken = default)
        {
            Session = null;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAuthService : ISupabaseAuthService
    {
        public bool IsConfigured => true;

        public event Action? SessionChanged
        {
            add { }
            remove { }
        }

        public Func<string, Task<AuthSession?>>? RefreshHandler { get; init; }

        public int RefreshCalls { get; private set; }

        public Task<WebAuthResult> SignInAsync(string identifier, string password, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<WebAuthResult> SignUpAsync(string username, string email, string password, string confirmPassword, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<WebAuthResult> SignInAdminAsync(string identifier, string password, string adminCode, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AuthSession?> RefreshSessionAsync(string refreshToken, CancellationToken cancellationToken = default)
        {
            RefreshCalls++;
            return RefreshHandler is null
                ? Task.FromResult<AuthSession?>(null)
                : RefreshHandler(refreshToken);
        }

        public Task SignOutAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        public List<string?> RequestBodies { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            string? body = request.Content is null
                ? null
                : request.Content.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult();
            RequestBodies.Add(body);
            return Task.FromResult(responder(request));
        }
    }
}
