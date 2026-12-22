using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using IskolarsSaanTayo.Web.Services.Auth;
using IskolarsSaanTayo.Web.Services.Places;
using Xunit;

namespace IskolarsSaanTayo.Tests.Web;

public class SupabaseSavedPlaceServiceTests
{
    private const string BaseUrl = "https://example.supabase.co";
    private const string AnonKey = "test-anon-key";
    private const string PlaceId = "11111111-1111-1111-1111-111111111111";
    private const string UserId = "user-1";
    private const string AccessToken = "access-token-1";

    [Fact]
    public void IsConfigured_MirrorsSupabaseOptions()
    {
        Assert.False(CreateService(configured: false).Service.IsConfigured);
        Assert.True(CreateService().Service.IsConfigured);
    }

    [Fact]
    public async Task GetSavedPlaceIdsAsync_Anonymous_ReturnsEmptySuccessWithoutHttp()
    {
        (SupabaseSavedPlaceService service, StubHttpMessageHandler handler, _) = CreateService(authenticated: false);

        SavedPlacesLoadResult result = await service.GetSavedPlaceIdsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(SavedPlaceFailureReason.None, result.FailureReason);
        Assert.Empty(result.SavedPlaceIds);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task GetSavedPlaceIdsAsync_Authenticated_FetchesAndMapsPlaceIds()
    {
        const string payload = """
            [
              { "place_id": "11111111-1111-1111-1111-111111111111" },
              { "place_id": " 22222222-2222-2222-2222-222222222222 " },
              { "place_id": "" },
              { "place_id": null }
            ]
            """;
        (SupabaseSavedPlaceService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.OK, payload);

        SavedPlacesLoadResult result = await service.GetSavedPlaceIdsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.SavedPlaceIds.Count);
        Assert.Contains(PlaceId, result.SavedPlaceIds);
        Assert.Contains("22222222-2222-2222-2222-222222222222", result.SavedPlaceIds);

        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(
            $"{BaseUrl}/rest/v1/saved_places?select=place_id&user_id=eq.{UserId}",
            request.RequestUri?.AbsoluteUri);
        Assert.Equal(AnonKey, GetHeader(request, "apikey"));
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        Assert.Equal(AccessToken, request.Headers.Authorization?.Parameter);
        Assert.Contains("application/json", request.Headers.Accept.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetSavedPlaceIdsAsync_ExpiredSession_RefreshesThenUsesNewToken()
    {
        AuthSession expired = CreateSession(accessToken: "old-token", expiresAtUtc: DateTimeOffset.UtcNow.AddMinutes(-5));
        AuthSession refreshed = CreateSession(accessToken: "new-token", expiresAtUtc: DateTimeOffset.UtcNow.AddHours(1));
        FakeAuthService authService = new() { RefreshHandler = _ => Task.FromResult<AuthSession?>(refreshed) };
        InMemorySessionStorage storage = new() { Session = expired };
        (SupabaseSavedPlaceService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.OK, "[]", storage: storage, authService: authService);

        SavedPlacesLoadResult result = await service.GetSavedPlaceIdsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(1, authService.RefreshCalls);
        Assert.Equal(expired.RefreshToken, authService.LastRefreshToken);
        Assert.Equal("new-token", Assert.Single(handler.Requests).Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task SavePlaceAsync_SendsPostWithIgnoreDuplicatesPreferenceAndPayload()
    {
        (SupabaseSavedPlaceService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.Created, string.Empty, includeJsonContent: false);

        BookmarkMutationResult result = await service.SavePlaceAsync(PlaceId);

        Assert.True(result.IsSuccess);
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"{BaseUrl}/rest/v1/saved_places", request.RequestUri?.AbsoluteUri);
        Assert.Equal("return=minimal,resolution=ignore-duplicates", GetHeader(request, "Prefer"));
        Assert.Equal(AccessToken, request.Headers.Authorization?.Parameter);

        using JsonDocument document = JsonDocument.Parse(handler.RequestBodies[0] ?? "{}");
        Assert.Equal(UserId, document.RootElement.GetProperty("user_id").GetString());
        Assert.Equal(PlaceId, document.RootElement.GetProperty("place_id").GetString());
    }

    [Fact]
    public async Task UnsavePlaceAsync_SendsDeleteForCurrentUserAndPlace()
    {
        (SupabaseSavedPlaceService service, StubHttpMessageHandler handler, _) =
            CreateServiceWithResponse(HttpStatusCode.NoContent, string.Empty, includeJsonContent: false);

        BookmarkMutationResult result = await service.UnsavePlaceAsync(PlaceId);

        Assert.True(result.IsSuccess);
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal(
            $"{BaseUrl}/rest/v1/saved_places?user_id=eq.{UserId}&place_id=eq.{PlaceId}",
            request.RequestUri?.AbsoluteUri);
        Assert.Equal(AnonKey, GetHeader(request, "apikey"));
        Assert.Equal(AccessToken, request.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task SavePlaceAsync_Unauthenticated_ReturnsAuthRequiredWithoutHttp()
    {
        (SupabaseSavedPlaceService service, StubHttpMessageHandler handler, _) =
            CreateService(authenticated: false);

        BookmarkMutationResult result = await service.SavePlaceAsync(PlaceId);

        Assert.False(result.IsSuccess);
        Assert.Equal(SavedPlaceFailureReason.AuthRequired, result.FailureReason);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task UnsavePlaceAsync_Unauthenticated_ReturnsAuthRequiredWithoutHttp()
    {
        (SupabaseSavedPlaceService service, StubHttpMessageHandler handler, _) =
            CreateService(authenticated: false);

        BookmarkMutationResult result = await service.UnsavePlaceAsync(PlaceId);

        Assert.False(result.IsSuccess);
        Assert.Equal(SavedPlaceFailureReason.AuthRequired, result.FailureReason);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("get")]
    [InlineData("save")]
    [InlineData("unsave")]
    public async Task Operations_WhenNotConfigured_ReturnNotConfiguredWithoutHttp(string operation)
    {
        (SupabaseSavedPlaceService service, StubHttpMessageHandler handler, _) =
            CreateService(configured: false, authenticated: true);

        await AssertFailureAsync(service, operation, SavedPlaceFailureReason.NotConfigured);

        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("get")]
    [InlineData("save")]
    [InlineData("unsave")]
    public async Task Operations_WhenRequestFailsToConnect_ReturnNetworkError(string operation)
    {
        (SupabaseSavedPlaceService service, _, _) = CreateService(
            responder: _ => throw new HttpRequestException("Simulated offline"));

        await AssertFailureAsync(service, operation, SavedPlaceFailureReason.NetworkError);
    }

    [Theory]
    [InlineData("get")]
    [InlineData("save")]
    [InlineData("unsave")]
    public async Task Operations_WhenRequestTimesOut_ReturnTimeout(string operation)
    {
        (SupabaseSavedPlaceService service, _, _) = CreateService(
            responder: _ => throw new TaskCanceledException("Simulated timeout"));

        await AssertFailureAsync(service, operation, SavedPlaceFailureReason.Timeout);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Operations_WhenServerReturnsAuthStatus_ReturnAuthRequired(HttpStatusCode status)
    {
        foreach (string operation in new[] { "get", "save", "unsave" })
        {
            (SupabaseSavedPlaceService service, _, _) =
                CreateServiceWithResponse(status, "{\"message\":\"denied\"}");

            await AssertFailureAsync(service, operation, SavedPlaceFailureReason.AuthRequired);
        }
    }

    [Fact]
    public async Task Operations_WhenServerReturnsServerError_ReturnServerError()
    {
        foreach (string operation in new[] { "get", "save", "unsave" })
        {
            (SupabaseSavedPlaceService service, _, _) =
                CreateServiceWithResponse(HttpStatusCode.InternalServerError, "{\"message\":\"error\"}");

            await AssertFailureAsync(service, operation, SavedPlaceFailureReason.ServerError);
        }
    }

    [Fact]
    public async Task GetSavedPlaceIdsAsync_WhenPayloadIsInvalid_ReturnsServerError()
    {
        (SupabaseSavedPlaceService service, _, _) =
            CreateServiceWithResponse(HttpStatusCode.OK, "not json");

        SavedPlacesLoadResult result = await service.GetSavedPlaceIdsAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(SavedPlaceFailureReason.ServerError, result.FailureReason);
        Assert.Empty(result.SavedPlaceIds);
    }

    private static async Task AssertFailureAsync(
        SupabaseSavedPlaceService service,
        string operation,
        SavedPlaceFailureReason expected)
    {
        switch (operation)
        {
            case "get":
                SavedPlacesLoadResult load = await service.GetSavedPlaceIdsAsync();
                Assert.False(load.IsSuccess);
                Assert.Equal(expected, load.FailureReason);
                Assert.False(string.IsNullOrWhiteSpace(load.ErrorMessage));
                Assert.Empty(load.SavedPlaceIds);
                break;
            case "save":
                BookmarkMutationResult save = await service.SavePlaceAsync(PlaceId);
                Assert.False(save.IsSuccess);
                Assert.Equal(expected, save.FailureReason);
                Assert.False(string.IsNullOrWhiteSpace(save.ErrorMessage));
                break;
            case "unsave":
                BookmarkMutationResult unsave = await service.UnsavePlaceAsync(PlaceId);
                Assert.False(unsave.IsSuccess);
                Assert.Equal(expected, unsave.FailureReason);
                Assert.False(string.IsNullOrWhiteSpace(unsave.ErrorMessage));
                break;
        }
    }

    private static (SupabaseSavedPlaceService Service, StubHttpMessageHandler Handler, InMemorySessionStorage Storage) CreateService(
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
        return (new SupabaseSavedPlaceService(httpClient, options, sessionStorage, resolvedAuth), handler, sessionStorage);
    }

    private static (SupabaseSavedPlaceService Service, StubHttpMessageHandler Handler, InMemorySessionStorage Storage) CreateServiceWithResponse(
        HttpStatusCode status,
        string json,
        bool includeJsonContent = true,
        InMemorySessionStorage? storage = null,
        FakeAuthService? authService = null) =>
        CreateService(
            responder: _ => includeJsonContent
                ? JsonResponse(status, json)
                : new HttpResponseMessage(status),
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
