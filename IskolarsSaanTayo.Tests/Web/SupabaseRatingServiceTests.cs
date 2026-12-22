using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using IskolarsSaanTayo.Web.Services.Auth;
using IskolarsSaanTayo.Web.Services.Places;
using Xunit;

namespace IskolarsSaanTayo.Tests.Web;

public class SupabaseRatingServiceTests
{
    private const string BaseUrl = "https://example.supabase.co";
    private const string AnonKey = "test-anon-key";
    private const string PlaceId = "11111111-1111-1111-1111-111111111111";
    private const string UserId = "user-1";
    private const string AccessToken = "access-token-1";

    private const string RatingsWithProfilesJson = """
        [
          {
            "id": "rating-1",
            "place_id": "11111111-1111-1111-1111-111111111111",
            "user_id": "user-1",
            "stars": 5,
            "comment": "Great study spot",
            "created_at": "2026-01-01T00:00:00+00:00",
            "updated_at": "2026-01-02T00:00:00+00:00",
            "profiles": { "username": "juan", "display_name": "Juan Dela Cruz" }
          },
          {
            "id": "rating-2",
            "place_id": "11111111-1111-1111-1111-111111111111",
            "user_id": "user-2",
            "stars": 4,
            "comment": "Nice",
            "created_at": "2026-01-01T00:00:00+00:00",
            "updated_at": "2026-01-01T00:00:00+00:00",
            "profiles": { "username": "maria", "display_name": "" }
          },
          {
            "id": "rating-3",
            "place_id": "11111111-1111-1111-1111-111111111111",
            "user_id": "user-3",
            "stars": 3,
            "comment": "",
            "created_at": "2026-01-01T00:00:00+00:00",
            "updated_at": "2026-01-01T00:00:00+00:00",
            "profiles": null
          }
        ]
        """;

    private const string RatingsAnonJson = """
        [
          {
            "id": "rating-1",
            "place_id": "11111111-1111-1111-1111-111111111111",
            "user_id": "user-1",
            "stars": 5,
            "comment": "Great study spot",
            "created_at": "2026-01-01T00:00:00+00:00",
            "updated_at": "2026-01-02T00:00:00+00:00"
          }
        ]
        """;

    private const string CreatedRatingJson = """
        [
          {
            "id": "rating-9",
            "place_id": "11111111-1111-1111-1111-111111111111",
            "user_id": "user-1",
            "stars": 5,
            "comment": "Great study spot",
            "created_at": "2026-01-01T00:00:00+00:00",
            "updated_at": "2026-01-01T00:00:00+00:00"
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
    public async Task GetRatingsForPlaceAsync_Authenticated_RequestsProfilesEmbedAndMapsReviewers()
    {
        (SupabaseRatingService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.OK, RatingsWithProfilesJson, authenticated: true);

        RatingLoadResult result = await service.GetRatingsForPlaceAsync(PlaceId);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Ratings.Count);

        PlaceRatingItem first = result.Ratings[0];
        Assert.Equal("rating-1", first.Id);
        Assert.Equal(PlaceId, first.PlaceId);
        Assert.Equal(UserId, first.UserId);
        Assert.Equal(5, first.Stars);
        Assert.Equal("Great study spot", first.Comment);
        Assert.Equal(DateTimeOffset.Parse("2026-01-01T00:00:00+00:00"), first.CreatedAt);
        Assert.Equal(DateTimeOffset.Parse("2026-01-02T00:00:00+00:00"), first.UpdatedAt);
        Assert.Equal("Juan Dela Cruz", first.ReviewerDisplayName);
        Assert.Equal("juan", first.ReviewerUsername);
        Assert.Equal("Juan Dela Cruz", first.EffectiveReviewerName);
        Assert.Equal("@maria", result.Ratings[1].EffectiveReviewerName);
        Assert.Equal("PUP Iskolar", result.Ratings[2].EffectiveReviewerName);

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(
            $"{BaseUrl}/rest/v1/place_ratings?place_id=eq.{PlaceId}&select=id,place_id,user_id,stars,comment,created_at,updated_at,profiles(username,display_name)&order=updated_at.desc",
            request.RequestUri?.AbsoluteUri);
        Assert.Equal(AnonKey, GetHeader(request, "apikey"));
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        Assert.Equal(AccessToken, request.Headers.Authorization?.Parameter);
        Assert.Contains("application/json", request.Headers.Accept.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetRatingsForPlaceAsync_Anonymous_OmitsProfilesEmbedAndUsesAnonKey()
    {
        (SupabaseRatingService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.OK, RatingsAnonJson, authenticated: false);

        RatingLoadResult result = await service.GetRatingsForPlaceAsync(PlaceId);

        Assert.True(result.IsSuccess);
        PlaceRatingItem rating = Assert.Single(result.Ratings);
        Assert.Equal("PUP Iskolar", rating.EffectiveReviewerName);
        Assert.Equal("PUP Iskolar", rating.EffectiveReviewerName);

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(
            $"{BaseUrl}/rest/v1/place_ratings?place_id=eq.{PlaceId}&select=id,place_id,user_id,stars,comment,created_at,updated_at&order=updated_at.desc",
            request.RequestUri?.AbsoluteUri);
        Assert.DoesNotContain("profiles", request.RequestUri!.AbsoluteUri, StringComparison.Ordinal);
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        Assert.Equal(AnonKey, request.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task GetRatingsForPlaceAsync_ExpiredSession_RefreshesThenUsesNewToken()
    {
        AuthSession expired = CreateSession(accessToken: "old-token", expiresAtUtc: DateTimeOffset.UtcNow.AddMinutes(-5));
        AuthSession refreshed = CreateSession(accessToken: "new-token", expiresAtUtc: DateTimeOffset.UtcNow.AddHours(1));
        FakeAuthService authService = new() { RefreshHandler = _ => Task.FromResult<AuthSession?>(refreshed) };
        InMemorySessionStorage storage = new() { Session = expired };
        (SupabaseRatingService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.OK, RatingsWithProfilesJson, authenticated: true, storage: storage, authService: authService);

        RatingLoadResult result = await service.GetRatingsForPlaceAsync(PlaceId);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, authService.RefreshCalls);
        Assert.Equal(expired.RefreshToken, authService.LastRefreshToken);
        Assert.Equal("new-token", Assert.Single(handler.Requests).Headers.Authorization?.Parameter);
        Assert.Contains("profiles", Assert.Single(handler.Requests).RequestUri!.AbsoluteUri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateRatingAsync_SendsPostWithHeadersPayloadAndMapsRepresentation()
    {
        (SupabaseRatingService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.Created, CreatedRatingJson, authenticated: true);

        RatingMutationResult result = await service.CreateRatingAsync(PlaceId, 5, "  Great study spot  ");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Rating);
        Assert.Equal("rating-9", result.Rating!.Id);
        Assert.Equal(5, result.Rating.Stars);
        Assert.Equal("Great study spot", result.Rating.Comment);

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"{BaseUrl}/rest/v1/place_ratings", request.RequestUri?.AbsoluteUri);
        Assert.Equal(AccessToken, request.Headers.Authorization?.Parameter);
        Assert.Equal("return=representation", GetHeader(request, "Prefer"));

        string body = handler.RequestBodies[0] ?? string.Empty;
        using JsonDocument document = JsonDocument.Parse(body);
        Assert.Equal(PlaceId, document.RootElement.GetProperty("place_id").GetString());
        Assert.Equal(UserId, document.RootElement.GetProperty("user_id").GetString());
        Assert.Equal(5, document.RootElement.GetProperty("stars").GetInt32());
        Assert.Equal("Great study spot", document.RootElement.GetProperty("comment").GetString());
    }

    [Fact]
    public async Task CreateRatingAsync_WhenConflict_ReturnsDuplicateRating()
    {
        (SupabaseRatingService service, _, _) =
            CreateServiceWithResponse(HttpStatusCode.Conflict, "{\"message\":\"duplicate\"}", authenticated: true);

        RatingMutationResult result = await service.CreateRatingAsync(PlaceId, 5, "Great");

        Assert.False(result.IsSuccess);
        Assert.Equal(RatingFailureReason.DuplicateRating, result.FailureReason);
        Assert.Null(result.Rating);
    }

    [Theory]
    [InlineData(0, "ok")]
    [InlineData(6, "ok")]
    [InlineData(-1, "ok")]
    [InlineData(4, "   ")]
    public async Task CreateRatingAsync_WithInvalidStarsOrTooLongComment_ReturnsValidationFailedWithoutHttp(int stars, string? comment)
    {
        if (stars == 4)
        {
            comment = new string('a', 501);
        }

        (SupabaseRatingService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.Created, CreatedRatingJson, authenticated: true);

        RatingMutationResult result = await service.CreateRatingAsync(PlaceId, stars, comment);

        Assert.False(result.IsSuccess);
        Assert.Equal(RatingFailureReason.ValidationFailed, result.FailureReason);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task CreateRatingAsync_Unauthenticated_ReturnsAuthRequiredWithoutHttp()
    {
        (SupabaseRatingService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.Created, CreatedRatingJson, authenticated: false);

        RatingMutationResult result = await service.CreateRatingAsync(PlaceId, 5, "Great");

        Assert.False(result.IsSuccess);
        Assert.Equal(RatingFailureReason.AuthRequired, result.FailureReason);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task UpdateRatingAsync_SendsPatchForOwnRatingAndMapsResponse()
    {
        (SupabaseRatingService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.OK, CreatedRatingJson, authenticated: true);

        RatingMutationResult result = await service.UpdateRatingAsync("rating-9", 4, " Updated ");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Rating);
        Assert.Equal("rating-9", result.Rating!.Id);

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Patch, request.Method);
        Assert.Equal(
            $"{BaseUrl}/rest/v1/place_ratings?id=eq.rating-9&user_id=eq.{UserId}",
            request.RequestUri?.AbsoluteUri);
        Assert.Equal("return=representation", GetHeader(request, "Prefer"));

        using JsonDocument document = JsonDocument.Parse(handler.RequestBodies[0] ?? "{}");
        Assert.Equal(4, document.RootElement.GetProperty("stars").GetInt32());
        Assert.Equal("Updated", document.RootElement.GetProperty("comment").GetString());
        Assert.False(document.RootElement.TryGetProperty("user_id", out _));
    }

    [Fact]
    public async Task UpdateRatingAsync_WhenResponseArrayIsEmpty_ReturnsNotFound()
    {
        (SupabaseRatingService service, _, _) =
            CreateServiceWithResponse(HttpStatusCode.OK, "[]", authenticated: true);

        RatingMutationResult result = await service.UpdateRatingAsync("rating-9", 4, "Updated");

        Assert.False(result.IsSuccess);
        Assert.Equal(RatingFailureReason.NotFound, result.FailureReason);
    }

    [Fact]
    public async Task DeleteRatingAsync_SendsDeleteForOwnRating()
    {
        (SupabaseRatingService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.NoContent, string.Empty, authenticated: true, includeJsonContent: false);

        RatingMutationResult result = await service.DeleteRatingAsync("rating-9");

        Assert.True(result.IsSuccess);
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal(
            $"{BaseUrl}/rest/v1/place_ratings?id=eq.rating-9&user_id=eq.{UserId}",
            request.RequestUri?.AbsoluteUri);
        Assert.Equal(AccessToken, request.Headers.Authorization?.Parameter);
    }

    [Theory]
    [InlineData("get")]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task Operations_WhenNotConfigured_ReturnNotConfiguredWithoutHttp(string operation)
    {
        (SupabaseRatingService service, StubHttpMessageHandler handler, _) =
            CreateService(configured: false, authenticated: true);

        await AssertNotConfiguredAsync(service, operation);

        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("get")]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task Operations_WhenRequestFailsToConnect_ReturnNetworkError(string operation)
    {
        (SupabaseRatingService service, _, _) = CreateService(
            responder: _ => throw new HttpRequestException("Simulated offline"),
            authenticated: true);

        await AssertFailureAsync(service, operation, RatingFailureReason.NetworkError);
    }

    [Theory]
    [InlineData("get")]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task Operations_WhenRequestTimesOut_ReturnTimeout(string operation)
    {
        (SupabaseRatingService service, _, _) = CreateService(
            responder: _ => throw new TaskCanceledException("Simulated timeout"),
            authenticated: true);

        await AssertFailureAsync(service, operation, RatingFailureReason.Timeout);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Operations_WhenServerReturnsAuthStatus_ReturnAuthRequired(HttpStatusCode status)
    {
        foreach (string operation in new[] { "get", "create", "update", "delete" })
        {
            (SupabaseRatingService service, _, _) =
                CreateServiceWithResponse(status, "{\"message\":\"denied\"}", authenticated: true);

            await AssertFailureAsync(service, operation, RatingFailureReason.AuthRequired);
        }
    }

    [Fact]
    public async Task Operations_WhenServerReturnsServerError_ReturnServerError()
    {
        foreach (string operation in new[] { "get", "create", "update", "delete" })
        {
            (SupabaseRatingService service, _, _) =
                CreateServiceWithResponse(HttpStatusCode.InternalServerError, "{\"message\":\"error\"}", authenticated: true);

            await AssertFailureAsync(service, operation, RatingFailureReason.ServerError);
        }
    }

    [Fact]
    public async Task GetRatingsForPlaceAsync_WhenPayloadIsInvalid_ReturnsServerError()
    {
        (SupabaseRatingService service, _, _) = CreateServiceWithResponse(HttpStatusCode.OK, "not json", authenticated: false);

        RatingLoadResult result = await service.GetRatingsForPlaceAsync(PlaceId);

        Assert.False(result.IsSuccess);
        Assert.Equal(RatingFailureReason.ServerError, result.FailureReason);
        Assert.Empty(result.Ratings);
    }

    private static async Task AssertNotConfiguredAsync(SupabaseRatingService service, string operation)
    {
        switch (operation)
        {
            case "get":
                RatingLoadResult load = await service.GetRatingsForPlaceAsync(PlaceId);
                Assert.False(load.IsSuccess);
                Assert.Equal(RatingFailureReason.NotConfigured, load.FailureReason);
                break;
            case "create":
                RatingMutationResult create = await service.CreateRatingAsync(PlaceId, 5, "Great");
                Assert.False(create.IsSuccess);
                Assert.Equal(RatingFailureReason.NotConfigured, create.FailureReason);
                break;
            case "update":
                RatingMutationResult update = await service.UpdateRatingAsync("rating-9", 4, "Updated");
                Assert.False(update.IsSuccess);
                Assert.Equal(RatingFailureReason.NotConfigured, update.FailureReason);
                break;
            case "delete":
                RatingMutationResult delete = await service.DeleteRatingAsync("rating-9");
                Assert.False(delete.IsSuccess);
                Assert.Equal(RatingFailureReason.NotConfigured, delete.FailureReason);
                break;
        }
    }

    private static async Task AssertFailureAsync(SupabaseRatingService service, string operation, RatingFailureReason expected)
    {
        switch (operation)
        {
            case "get":
                RatingLoadResult load = await service.GetRatingsForPlaceAsync(PlaceId);
                Assert.False(load.IsSuccess);
                Assert.Equal(expected, load.FailureReason);
                Assert.False(string.IsNullOrWhiteSpace(load.ErrorMessage));
                break;
            case "create":
                RatingMutationResult create = await service.CreateRatingAsync(PlaceId, 5, "Great");
                Assert.False(create.IsSuccess);
                Assert.Equal(expected, create.FailureReason);
                Assert.False(string.IsNullOrWhiteSpace(create.ErrorMessage));
                break;
            case "update":
                RatingMutationResult update = await service.UpdateRatingAsync("rating-9", 4, "Updated");
                Assert.False(update.IsSuccess);
                Assert.Equal(expected, update.FailureReason);
                Assert.False(string.IsNullOrWhiteSpace(update.ErrorMessage));
                break;
            case "delete":
                RatingMutationResult delete = await service.DeleteRatingAsync("rating-9");
                Assert.False(delete.IsSuccess);
                Assert.Equal(expected, delete.FailureReason);
                Assert.False(string.IsNullOrWhiteSpace(delete.ErrorMessage));
                break;
        }
    }

    private static (SupabaseRatingService Service, StubHttpMessageHandler Handler, InMemorySessionStorage Storage) CreateService(
        Func<HttpRequestMessage, HttpResponseMessage>? responder = null,
        bool configured = true,
        bool authenticated = true,
        InMemorySessionStorage? storage = null,
        FakeAuthService? authService = null,
        string url = BaseUrl)
    {
        StubHttpMessageHandler handler = new(responder ?? (_ => JsonResponse(HttpStatusCode.OK, "[]")));
        HttpClient httpClient = new(handler);
        SupabaseOptions options = configured
            ? new SupabaseOptions { Url = url, AnonKey = AnonKey }
            : new SupabaseOptions();
        InMemorySessionStorage sessionStorage = storage ?? new InMemorySessionStorage();
        if (storage is null && authenticated)
        {
            sessionStorage.Session = CreateSession();
        }

        ISupabaseAuthService resolvedAuth = authService ?? new FakeAuthService();
        return (new SupabaseRatingService(httpClient, options, sessionStorage, resolvedAuth), handler, sessionStorage);
    }

    private static (SupabaseRatingService Service, StubHttpMessageHandler Handler, InMemorySessionStorage Storage) CreateServiceWithResponse(
        HttpStatusCode status,
        string json,
        bool authenticated,
        bool includeJsonContent = true,
        InMemorySessionStorage? storage = null,
        FakeAuthService? authService = null) =>
        CreateService(
            responder: _ => includeJsonContent
                ? JsonResponse(status, json)
                : new HttpResponseMessage(status),
            authenticated: authenticated,
            storage: storage,
            authService: authService);

    private static AuthSession CreateSession(
        string accessToken = AccessToken,
        DateTimeOffset? expiresAtUtc = null) => new()
    {
        UserId = UserId,
        Username = "juan",
        DisplayName = "Juan Dela Cruz",
        Email = "juan@pup.edu.ph",
        AccessToken = accessToken,
        RefreshToken = "refresh-token-1",
        ExpiresAtUtc = expiresAtUtc ?? DateTimeOffset.UtcNow.AddHours(1)
    };

    private static string? GetHeader(HttpRequestMessage request, string name) =>
        request.Headers.TryGetValues(name, out IEnumerable<string>? values) ? values.FirstOrDefault() : null;

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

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

        public string? LastRefreshToken { get; private set; }

        public Task<WebAuthResult> SignInAsync(string identifier, string password, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<WebAuthResult> SignUpAsync(string username, string email, string password, string confirmPassword, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<WebAuthResult> SignInAdminAsync(string identifier, string password, string adminCode, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AuthSession?> RefreshSessionAsync(string refreshToken, CancellationToken cancellationToken = default)
        {
            RefreshCalls++;
            LastRefreshToken = refreshToken;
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
