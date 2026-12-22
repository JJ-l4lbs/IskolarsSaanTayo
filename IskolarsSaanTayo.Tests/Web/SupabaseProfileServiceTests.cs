using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using IskolarsSaanTayo.Web.Services.Auth;
using IskolarsSaanTayo.Web.Services.Profile;
using Xunit;

namespace IskolarsSaanTayo.Tests.Web;

public class SupabaseProfileServiceTests
{
    private const string BaseUrl = "https://example.supabase.co";
    private const string AnonKey = "test-anon-key";
    private const string UserId = "user-1";
    private const string AccessToken = "access-token-1";

    private const string ProfileRowJson = """
        [
          {
            "id": "user-1",
            "username": "juan_pup",
            "display_name": "Juan Dela Cruz",
            "bio": "BSCS Iskolar",
            "role": "user"
          }
        ]
        """;

    private const string UpdatedProfileRowJson = """
        [
          {
            "id": "user-1",
            "username": "juan_pup",
            "display_name": "Juan Updated",
            "bio": "Coffee + Code",
            "role": "user"
          }
        ]
        """;

    private const string MyReviewsJson = """
        [
          {
            "id": "rating-1",
            "place_id": "place-1",
            "user_id": "user-1",
            "stars": 5,
            "comment": "Fast Wi-Fi",
            "created_at": "2026-01-01T00:00:00+00:00",
            "updated_at": "2026-01-02T00:00:00+00:00",
            "places": { "name": "Quiet Corner", "category": "Study Nook" }
          },
          {
            "id": "rating-2",
            "place_id": "place-2",
            "user_id": "user-1",
            "stars": 4,
            "comment": "Great silog",
            "created_at": "2026-01-01T00:00:00+00:00",
            "updated_at": "2026-01-01T00:00:00+00:00",
            "places": null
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
    public async Task GetCurrentProfileAsync_WhenNotConfigured_ReturnsNotConfiguredWithoutHttpRequest()
    {
        (SupabaseProfileService service, StubHttpMessageHandler handler, _, _) =
            CreateService(configured: false, session: CreateSession());

        ProfileLoadResult result = await service.GetCurrentProfileAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(ProfileFailureReason.NotConfigured, result.FailureReason);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task GetCurrentProfileAsync_WhenAnonymous_ReturnsAuthRequiredWithoutHttpRequest()
    {
        (SupabaseProfileService service, StubHttpMessageHandler handler, _, _) =
            CreateService(session: null);

        ProfileLoadResult result = await service.GetCurrentProfileAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(ProfileFailureReason.AuthRequired, result.FailureReason);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task GetCurrentProfileAsync_HappyPath_MapsProfileAndHydratesEmail()
    {
        (SupabaseProfileService service, StubHttpMessageHandler handler, _, _) =
            CreateService(
                session: CreateSession(),
                handler: new StubHttpMessageHandler(_ => JsonResponse(HttpStatusCode.OK, ProfileRowJson)));

        ProfileLoadResult result = await service.GetCurrentProfileAsync();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Profile);
        Assert.Equal("user-1", result.Profile!.Id);
        Assert.Equal("juan_pup", result.Profile.Username);
        Assert.Equal("juan@pup.edu.ph", result.Profile.Email);
        Assert.Equal("Juan Dela Cruz", result.Profile.DisplayName);
        Assert.Equal("BSCS Iskolar", result.Profile.Bio);
        Assert.Equal("user", result.Profile.Role);
        Assert.Equal("Juan Dela Cruz", result.Profile.EffectiveDisplayName);
        Assert.Equal("J", result.Profile.AvatarInitial);

        RecordedRequest request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(
            $"{BaseUrl}/rest/v1/profiles?id=eq.user-1&select=id,username,display_name,bio,role",
            request.RequestUri);
        Assert.Equal(AnonKey, request.ApiKey);
        Assert.Equal($"Bearer {AccessToken}", request.Authorization);
    }

    [Fact]
    public void UserProfileItem_EffectiveDisplayNameAndAvatarInitial_FallBackGracefully()
    {
        UserProfileItem withUsername = new(Username: "maria_k", DisplayName: "   ");
        Assert.Equal("maria_k", withUsername.EffectiveDisplayName);
        Assert.Equal("M", withUsername.AvatarInitial);

        UserProfileItem empty = new();
        Assert.Equal("PUP Iskolar", empty.EffectiveDisplayName);
        Assert.Equal("P", empty.AvatarInitial);
    }

    [Fact]
    public async Task GetCurrentProfileAsync_WhenTokenExpiring_RefreshesSessionAndUsesNewToken()
    {
        AuthSession expiringSession = CreateSession(expiresAt: DateTimeOffset.UtcNow.AddSeconds(10));
        AuthSession refreshedSession = CreateSession(accessToken: "refreshed-token-2");
        FakeAuthService authService = new() { RefreshResult = refreshedSession };

        (SupabaseProfileService service, StubHttpMessageHandler handler, _, _) =
            CreateService(
                session: expiringSession,
                authService: authService,
                handler: new StubHttpMessageHandler(_ => JsonResponse(HttpStatusCode.OK, ProfileRowJson)));

        ProfileLoadResult result = await service.GetCurrentProfileAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(1, authService.RefreshCalls);
        RecordedRequest request = Assert.Single(handler.Requests);
        Assert.Equal("Bearer refreshed-token-2", request.Authorization);
    }

    [Fact]
    public async Task GetCurrentProfileAsync_WhenEmptyArray_ReturnsNotFound()
    {
        (SupabaseProfileService service, _, _, _) =
            CreateService(
                session: CreateSession(),
                handler: new StubHttpMessageHandler(_ => JsonResponse(HttpStatusCode.OK, "[]")));

        ProfileLoadResult result = await service.GetCurrentProfileAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(ProfileFailureReason.NotFound, result.FailureReason);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, ProfileFailureReason.AuthRequired)]
    [InlineData(HttpStatusCode.Forbidden, ProfileFailureReason.AuthRequired)]
    [InlineData(HttpStatusCode.InternalServerError, ProfileFailureReason.ServerError)]
    public async Task GetCurrentProfileAsync_MapsHttpFailureStatuses(
        HttpStatusCode statusCode,
        ProfileFailureReason expectedReason)
    {
        (SupabaseProfileService service, _, _, _) =
            CreateService(
                session: CreateSession(),
                handler: new StubHttpMessageHandler(_ => new HttpResponseMessage(statusCode)));

        ProfileLoadResult result = await service.GetCurrentProfileAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedReason, result.FailureReason);
    }

    [Fact]
    public async Task GetCurrentProfileAsync_HandlesNetworkAndTimeoutErrors()
    {
        (SupabaseProfileService networkService, _, _, _) =
            CreateService(
                session: CreateSession(),
                handler: new StubHttpMessageHandler(_ => throw new HttpRequestException("offline")));

        ProfileLoadResult networkResult = await networkService.GetCurrentProfileAsync();
        Assert.False(networkResult.IsSuccess);
        Assert.Equal(ProfileFailureReason.NetworkError, networkResult.FailureReason);

        (SupabaseProfileService timeoutService, _, _, _) =
            CreateService(
                session: CreateSession(),
                handler: new StubHttpMessageHandler(_ => throw new TaskCanceledException("timeout")));

        ProfileLoadResult timeoutResult = await timeoutService.GetCurrentProfileAsync();
        Assert.False(timeoutResult.IsSuccess);
        Assert.Equal(ProfileFailureReason.Timeout, timeoutResult.FailureReason);
    }

    [Fact]
    public async Task UpdateProfileAsync_SendsPatchWithoutRoleAndSyncsSessionDisplayName()
    {
        AuthSession initialSession = CreateSession();
        (SupabaseProfileService service, StubHttpMessageHandler handler, FakeSessionStorage storage, _) =
            CreateService(
                session: initialSession,
                handler: new StubHttpMessageHandler(_ => JsonResponse(HttpStatusCode.OK, UpdatedProfileRowJson)));

        ProfileUpdateResult result = await service.UpdateProfileAsync("  Juan Updated  ", "  Coffee + Code  ");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Profile);
        Assert.Equal("Juan Updated", result.Profile!.DisplayName);
        Assert.Equal("Coffee + Code", result.Profile.Bio);
        Assert.Equal("juan@pup.edu.ph", result.Profile.Email);

        RecordedRequest request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Patch, request.Method);
        Assert.Equal($"{BaseUrl}/rest/v1/profiles?id=eq.user-1", request.RequestUri);
        Assert.Equal("return=representation", request.Prefer);

        using JsonDocument doc = JsonDocument.Parse(request.Body!);
        Assert.Equal("Juan Updated", doc.RootElement.GetProperty("display_name").GetString());
        Assert.Equal("Coffee + Code", doc.RootElement.GetProperty("bio").GetString());
        Assert.False(doc.RootElement.TryGetProperty("role", out _));

        Assert.Equal(1, storage.SetCalls);
        Assert.Equal("Juan Updated", storage.StoredSession?.DisplayName);
    }

    [Fact]
    public async Task UpdateProfileAsync_WhenExceedsMaxLengths_ReturnsValidationFailedWithoutHttp()
    {
        (SupabaseProfileService service, StubHttpMessageHandler handler, _, _) =
            CreateService(session: CreateSession());

        ProfileUpdateResult longName = await service.UpdateProfileAsync(new string('a', 81), "ok");
        Assert.False(longName.IsSuccess);
        Assert.Equal(ProfileFailureReason.ValidationFailed, longName.FailureReason);

        ProfileUpdateResult longBio = await service.UpdateProfileAsync("ok", new string('b', 301));
        Assert.False(longBio.IsSuccess);
        Assert.Equal(ProfileFailureReason.ValidationFailed, longBio.FailureReason);

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task UpdateProfileAsync_WhenAnonymousOrEmptyResponse_ReturnsExpectedFailures()
    {
        (SupabaseProfileService anonService, StubHttpMessageHandler anonHandler, _, _) =
            CreateService(session: null);

        ProfileUpdateResult anonResult = await anonService.UpdateProfileAsync("Name", "Bio");
        Assert.False(anonResult.IsSuccess);
        Assert.Equal(ProfileFailureReason.AuthRequired, anonResult.FailureReason);
        Assert.Empty(anonHandler.Requests);

        (SupabaseProfileService emptyService, _, _, _) =
            CreateService(
                session: CreateSession(),
                handler: new StubHttpMessageHandler(_ => JsonResponse(HttpStatusCode.OK, "[]")));

        ProfileUpdateResult emptyResult = await emptyService.UpdateProfileAsync("Name", "Bio");
        Assert.False(emptyResult.IsSuccess);
        Assert.Equal(ProfileFailureReason.NotFound, emptyResult.FailureReason);
    }

    [Fact]
    public async Task GetMyReviewsAsync_HappyPath_MapsEmbeddedPlaceAndNullPlaceFallback()
    {
        (SupabaseProfileService service, StubHttpMessageHandler handler, _, _) =
            CreateService(
                session: CreateSession(),
                handler: new StubHttpMessageHandler(_ => JsonResponse(HttpStatusCode.OK, MyReviewsJson)));

        UserReviewsLoadResult result = await service.GetMyReviewsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Reviews.Count);

        UserReviewItem first = result.Reviews[0];
        Assert.Equal("rating-1", first.Id);
        Assert.Equal("place-1", first.PlaceId);
        Assert.Equal("Quiet Corner", first.PlaceName);
        Assert.Equal("Quiet Corner", first.EffectivePlaceName);
        Assert.Equal("Study Nook", first.PlaceCategory);
        Assert.Equal(5, first.Stars);
        Assert.Equal("Fast Wi-Fi", first.Comment);

        UserReviewItem second = result.Reviews[1];
        Assert.Equal("rating-2", second.Id);
        Assert.Equal(string.Empty, second.PlaceName);
        Assert.Equal("Unnamed Place", second.EffectivePlaceName);
        Assert.Equal(string.Empty, second.PlaceCategory);

        RecordedRequest request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(
            $"{BaseUrl}/rest/v1/place_ratings?user_id=eq.user-1&select=id,place_id,user_id,stars,comment,created_at,updated_at,places(name,category)&order=updated_at.desc",
            request.RequestUri);
    }

    [Fact]
    public async Task GetMyReviewsAsync_WhenAnonymousOrError_ReturnsExpectedFailures()
    {
        (SupabaseProfileService anonService, StubHttpMessageHandler anonHandler, _, _) =
            CreateService(session: null);

        UserReviewsLoadResult anonResult = await anonService.GetMyReviewsAsync();
        Assert.False(anonResult.IsSuccess);
        Assert.Equal(ProfileFailureReason.AuthRequired, anonResult.FailureReason);
        Assert.Empty(anonHandler.Requests);

        (SupabaseProfileService networkService, _, _, _) =
            CreateService(
                session: CreateSession(),
                handler: new StubHttpMessageHandler(_ => throw new HttpRequestException("offline")));

        UserReviewsLoadResult networkResult = await networkService.GetMyReviewsAsync();
        Assert.False(networkResult.IsSuccess);
        Assert.Equal(ProfileFailureReason.NetworkError, networkResult.FailureReason);
    }

    private static (
        SupabaseProfileService Service,
        StubHttpMessageHandler Handler,
        FakeSessionStorage Storage,
        FakeAuthService AuthService) CreateService(
        bool configured = true,
        AuthSession? session = null,
        FakeAuthService? authService = null,
        StubHttpMessageHandler? handler = null)
    {
        SupabaseOptions options = new()
        {
            Url = configured ? BaseUrl : string.Empty,
            AnonKey = configured ? AnonKey : string.Empty
        };

        StubHttpMessageHandler actualHandler = handler ?? new StubHttpMessageHandler(_ => JsonResponse(HttpStatusCode.OK, "[]"));
        HttpClient httpClient = new(actualHandler);
        FakeSessionStorage storage = new() { StoredSession = session };
        FakeAuthService actualAuth = authService ?? new FakeAuthService();

        SupabaseProfileService service = new(httpClient, options, storage, actualAuth);
        return (service, actualHandler, storage, actualAuth);
    }

    private static AuthSession CreateSession(
        string accessToken = AccessToken,
        DateTimeOffset? expiresAt = null) => new()
        {
            UserId = UserId,
            Username = "juan_pup",
            Email = "juan@pup.edu.ph",
            DisplayName = "Juan Dela Cruz",
            Role = "user",
            AccessToken = accessToken,
            RefreshToken = "refresh-token-1",
            ExpiresAtUtc = expiresAt ?? DateTimeOffset.UtcNow.AddHours(1)
        };

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed record RecordedRequest(
        HttpMethod Method,
        string RequestUri,
        string? ApiKey,
        string? Authorization,
        string? Prefer,
        string? Body);

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public List<RecordedRequest> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            string? body = request.Content is not null
                ? await request.Content.ReadAsStringAsync(cancellationToken)
                : null;

            string? apiKey = request.Headers.TryGetValues("apikey", out IEnumerable<string>? keys)
                ? keys.FirstOrDefault()
                : null;
            string? prefer = request.Headers.TryGetValues("Prefer", out IEnumerable<string>? prefers)
                ? prefers.FirstOrDefault()
                : null;

            Requests.Add(new RecordedRequest(
                request.Method,
                request.RequestUri?.ToString() ?? string.Empty,
                apiKey,
                request.Headers.Authorization?.ToString(),
                prefer,
                body));

            return _responder(request);
        }
    }

    private sealed class FakeSessionStorage : ISessionStorage
    {
        public AuthSession? StoredSession { get; set; }

        public int SetCalls { get; private set; }

        public Task<AuthSession?> GetSessionAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(StoredSession);

        public Task SetSessionAsync(AuthSession session, CancellationToken cancellationToken = default)
        {
            SetCalls++;
            StoredSession = session;
            return Task.CompletedTask;
        }

        public Task ClearSessionAsync(CancellationToken cancellationToken = default)
        {
            StoredSession = null;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAuthService : ISupabaseAuthService
    {
        public event Action? SessionChanged { add { } remove { } }

        public bool IsConfigured => true;

        public AuthSession? RefreshResult { get; set; }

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
            return Task.FromResult(RefreshResult);
        }

        public Task SignOutAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
