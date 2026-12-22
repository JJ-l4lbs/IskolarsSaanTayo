using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using IskolarsSaanTayo.Web.Services.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using Xunit;

namespace IskolarsSaanTayo.Tests.Web;

public class SupabaseAuthStateProviderTests
{
    private const string BaseUrl = "https://example.supabase.co";
    private const string AnonKey = "test-anon-key";

    [Fact]
    public async Task GetAuthenticationStateAsync_WithNoStoredSession_ReturnsAnonymous()
    {
        InMemorySessionStorage storage = new();
        FakeAuthService authService = new();
        using SupabaseAuthStateProvider provider = new(storage, authService);

        AuthenticationState state = await provider.GetAuthenticationStateAsync();

        Assert.False(state.User.Identity?.IsAuthenticated ?? false);
        Assert.Equal(0, authService.RefreshCalls);
    }

    [Fact]
    public async Task GetAuthenticationStateAsync_WithValidRestoredSession_MapsClaims()
    {
        InMemorySessionStorage storage = new()
        {
            Session = new AuthSession
            {
                UserId = "user-1",
                Username = "iskolar1",
                Email = "iskolar1@pup.edu.ph",
                DisplayName = "Isko",
                Role = "admin",
                AccessToken = "access-token",
                RefreshToken = "refresh-token",
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(1)
            }
        };
        FakeAuthService authService = new();
        using SupabaseAuthStateProvider provider = new(storage, authService);

        AuthenticationState state = await provider.GetAuthenticationStateAsync();

        ClaimsPrincipal user = state.User;
        Assert.True(user.Identity?.IsAuthenticated);
        Assert.Equal(SupabaseAuthStateProvider.AuthenticationType, user.Identity?.AuthenticationType);
        Assert.Equal("user-1", user.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal("iskolar1", user.FindFirst(ClaimTypes.Name)?.Value);
        Assert.Equal("iskolar1@pup.edu.ph", user.FindFirst(ClaimTypes.Email)?.Value);
        Assert.Equal("admin", user.FindFirst(ClaimTypes.Role)?.Value);
        Assert.Equal("Isko", user.FindFirst("display_name")?.Value);
        Assert.True(user.IsInRole("admin"));
        Assert.Equal(0, authService.RefreshCalls);
    }

    [Fact]
    public async Task GetAuthenticationStateAsync_WithExpiredSession_RefreshesToken()
    {
        AuthSession expired = new()
        {
            UserId = "user-1",
            Username = "iskolar1",
            Email = "iskolar1@pup.edu.ph",
            DisplayName = "old-display",
            Role = "user",
            AccessToken = "old-access-token",
            RefreshToken = "old-refresh-token",
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5)
        };
        AuthSession refreshed = new()
        {
            UserId = "user-1",
            Username = "iskolar1",
            Email = "iskolar1@pup.edu.ph",
            DisplayName = "fresh-display",
            Role = "user",
            AccessToken = "new-access-token",
            RefreshToken = "new-refresh-token",
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(1)
        };
        InMemorySessionStorage storage = new() { Session = expired };
        FakeAuthService authService = new()
        {
            RefreshHandler = token =>
            {
                storage.Session = refreshed;
                return Task.FromResult<AuthSession?>(refreshed);
            }
        };
        using SupabaseAuthStateProvider provider = new(storage, authService);

        AuthenticationState state = await provider.GetAuthenticationStateAsync();

        Assert.True(state.User.Identity?.IsAuthenticated);
        Assert.Equal("iskolar1", state.User.Identity?.Name);
        Assert.Equal("fresh-display", state.User.FindFirst("display_name")?.Value);
        Assert.Equal(1, authService.RefreshCalls);
        Assert.Equal("old-refresh-token", authService.LastRefreshToken);
        Assert.Same(refreshed, storage.Session);
    }

    [Fact]
    public async Task GetAuthenticationStateAsync_WhenRefreshFails_ClearsStorageAndReturnsAnonymous()
    {
        InMemorySessionStorage storage = new()
        {
            Session = new AuthSession
            {
                UserId = "user-1",
                Username = "iskolar1",
                Email = "iskolar1@pup.edu.ph",
                Role = "user",
                AccessToken = "expired-access-token",
                RefreshToken = "stale-refresh-token",
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5)
            }
        };
        FakeAuthService authService = new()
        {
            RefreshHandler = _ => Task.FromResult<AuthSession?>(null)
        };
        using SupabaseAuthStateProvider provider = new(storage, authService);

        AuthenticationState state = await provider.GetAuthenticationStateAsync();

        Assert.False(state.User.Identity?.IsAuthenticated ?? false);
        Assert.Equal(1, authService.RefreshCalls);
        Assert.Null(storage.Session);
    }

    [Fact]
    public async Task GetAuthenticationStateAsync_WithExpiredSessionAndNoRefreshToken_ClearsStorage()
    {
        InMemorySessionStorage storage = new()
        {
            Session = new AuthSession
            {
                UserId = "user-1",
                Username = "iskolar1",
                Email = "iskolar1@pup.edu.ph",
                Role = "user",
                AccessToken = "expired-access-token",
                RefreshToken = string.Empty,
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5)
            }
        };
        FakeAuthService authService = new();
        using SupabaseAuthStateProvider provider = new(storage, authService);

        AuthenticationState state = await provider.GetAuthenticationStateAsync();

        Assert.False(state.User.Identity?.IsAuthenticated ?? false);
        Assert.Equal(0, authService.RefreshCalls);
        Assert.Null(storage.Session);
    }

    [Fact]
    public async Task SessionChanged_OnSignInAndSignOut_NotifiesAuthenticationStateChanged()
    {
        InMemorySessionStorage storage = new();
        StubHttpMessageHandler handler = new();
        handler.OnJson("/rest/v1/rpc/resolve_username_email", "\"iskolar1@pup.edu.ph\"");
        handler.OnJson(
            "/auth/v1/token?grant_type=password",
            """
            {
              "access_token": "access-token-1",
              "token_type": "bearer",
              "expires_in": 3600,
              "refresh_token": "refresh-token-1",
              "user": { "id": "user-1", "email": "iskolar1@pup.edu.ph" }
            }
            """);
        handler.OnJson(
            "/rest/v1/profiles?id=eq.user-1&select=id,username,display_name,bio,role",
            """
            [
              { "id": "user-1", "username": "iskolar1", "display_name": "Iskolar Uno", "bio": "", "role": "user" }
            ]
            """);
        handler.On("/auth/v1/logout", () => new HttpResponseMessage(HttpStatusCode.NoContent));

        using HttpClient httpClient = new(handler);
        SupabaseAuthService authService = new(
            httpClient,
            new SupabaseOptions { Url = BaseUrl, AnonKey = AnonKey },
            storage);
        using SupabaseAuthStateProvider provider = new(storage, authService);

        List<Task<AuthenticationState>> notifications = [];
        provider.AuthenticationStateChanged += task => notifications.Add(task);

        WebAuthResult result = await authService.SignInAsync("iskolar1", "secret12");

        Assert.True(result.Succeeded);
        Task<AuthenticationState> signInNotification = Assert.Single(notifications);

        AuthenticationState signedInState = await signInNotification;
        Assert.True(signedInState.User.Identity?.IsAuthenticated);
        Assert.Equal("iskolar1", signedInState.User.Identity?.Name);
        Assert.Equal("Iskolar Uno", signedInState.User.FindFirst("display_name")?.Value);

        await authService.SignOutAsync();

        Assert.Equal(2, notifications.Count);
        AuthenticationState signedOutState = await notifications[1];
        Assert.False(signedOutState.User.Identity?.IsAuthenticated ?? false);
        Assert.Null(storage.Session);
    }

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

        public event Action? SessionChanged;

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

        public void RaiseSessionChanged() => SessionChanged?.Invoke();
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly List<(string PathAndQuery, Func<HttpResponseMessage> Responder)> _routes = [];

        public StubHttpMessageHandler On(string pathAndQuery, Func<HttpResponseMessage> responder)
        {
            _routes.Add((pathAndQuery, responder));
            return this;
        }

        public StubHttpMessageHandler OnJson(string pathAndQuery, string json, HttpStatusCode status = HttpStatusCode.OK) =>
            On(pathAndQuery, () => JsonResponse(status, json));

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string pathAndQuery = request.RequestUri?.PathAndQuery ?? string.Empty;

            foreach ((string route, Func<HttpResponseMessage> responder) in _routes)
            {
                if (string.Equals(route, pathAndQuery, StringComparison.Ordinal))
                {
                    return Task.FromResult(responder());
                }
            }

            throw new InvalidOperationException($"No stub route matched {request.Method} {pathAndQuery}.");
        }
    }
}
