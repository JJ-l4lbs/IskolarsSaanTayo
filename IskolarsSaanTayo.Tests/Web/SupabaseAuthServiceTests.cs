using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using IskolarsSaanTayo.Web.Services.Auth;
using Xunit;

namespace IskolarsSaanTayo.Tests.Web;

public class SupabaseAuthServiceTests
{
    private const string BaseUrl = "https://example.supabase.co";
    private const string AnonKey = "test-anon-key";

    private const string TokenSuccessJson = """
        {
          "access_token": "access-token-1",
          "token_type": "bearer",
          "expires_in": 3600,
          "refresh_token": "refresh-token-1",
          "user": { "id": "user-1", "email": "iskolar1@pup.edu.ph" }
        }
        """;

    private const string ProfileUserJson = """
        [
          {
            "id": "user-1",
            "username": "iskolar1",
            "display_name": "iskolar1",
            "bio": "",
            "role": "user"
          }
        ]
        """;

    private const string ProfileAdminJson = """
        [
          {
            "id": "user-1",
            "username": "iskolar1",
            "display_name": "iskolar1",
            "bio": "",
            "role": "admin"
          }
        ]
        """;

    private const string ProfilePath = "/rest/v1/profiles?id=eq.user-1&select=id,username,display_name,bio,role";

    [Fact]
    public async Task AuthMethods_WhenNotConfigured_ReturnNotConfiguredWithoutNetworkCalls()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService(configured: false);

        Assert.False(service.IsConfigured);

        WebAuthResult signIn = await service.SignInAsync("iskolar1", "secret12");
        WebAuthResult signUp = await service.SignUpAsync("newbie", "newbie@pup.edu.ph", "secret12", "secret12");
        WebAuthResult adminSignIn = await service.SignInAdminAsync("iskolar1", "secret12", "code-123");

        Assert.False(signIn.Succeeded);
        Assert.Equal(WebAuthFailureReason.NotConfigured, signIn.Reason);
        Assert.Equal(WebAuthFailureReason.NotConfigured, signUp.Reason);
        Assert.Equal(WebAuthFailureReason.NotConfigured, adminSignIn.Reason);
        Assert.Empty(handler.Requests);
        Assert.Null(storage.Session);
    }

    [Fact]
    public void IsConfigured_IsFalse_ForInvalidUrl()
    {
        SupabaseOptions options = new() { Url = "not-a-url", AnonKey = AnonKey };

        Assert.False(options.IsConfigured);
    }

    [Fact]
    public async Task SignInAsync_WithUsername_ResolvesEmailThenSignsInAndPersistsSession()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson("/rest/v1/rpc/resolve_username_email", "\"iskolar1@pup.edu.ph\"");
        handler.OnJson("/auth/v1/token?grant_type=password", TokenSuccessJson);
        handler.OnJson(ProfilePath, ProfileUserJson);

        int notifications = 0;
        service.SessionChanged += () => notifications++;

        WebAuthResult result = await service.SignInAsync("  iskolar1  ", "secret12");

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Session);

        AuthSession session = result.Session!;
        Assert.Equal("user-1", session.UserId);
        Assert.Equal("iskolar1", session.Username);
        Assert.Equal("iskolar1@pup.edu.ph", session.Email);
        Assert.Equal("iskolar1", session.DisplayName);
        Assert.Equal("user", session.Role);
        Assert.Equal("access-token-1", session.AccessToken);
        Assert.Equal("refresh-token-1", session.RefreshToken);
        Assert.True(session.ExpiresAtUtc > DateTimeOffset.UtcNow);
        Assert.Same(session, storage.Session);
        Assert.Equal(1, notifications);

        Assert.Equal(3, handler.Requests.Count);

        RecordedRequest resolve = handler.Requests[0];
        Assert.Equal(HttpMethod.Post, resolve.Method);
        Assert.Equal("/rest/v1/rpc/resolve_username_email", resolve.PathAndQuery);
        Assert.Equal(AnonKey, resolve.ApiKey);
        Assert.Equal("Bearer", resolve.AuthScheme);
        Assert.Equal(AnonKey, resolve.AuthParameter);
        using (JsonDocument body = JsonDocument.Parse(resolve.Body!))
        {
            Assert.Equal("iskolar1", body.RootElement.GetProperty("p_username").GetString());
        }

        RecordedRequest token = handler.Requests[1];
        Assert.Equal("/auth/v1/token?grant_type=password", token.PathAndQuery);
        Assert.Equal(AnonKey, token.ApiKey);
        using (JsonDocument body = JsonDocument.Parse(token.Body!))
        {
            Assert.Equal("iskolar1@pup.edu.ph", body.RootElement.GetProperty("email").GetString());
            Assert.Equal("secret12", body.RootElement.GetProperty("password").GetString());
        }

        RecordedRequest profile = handler.Requests[2];
        Assert.Equal(HttpMethod.Get, profile.Method);
        Assert.Equal(ProfilePath, profile.PathAndQuery);
        Assert.Equal(AnonKey, profile.ApiKey);
        Assert.Equal("Bearer", profile.AuthScheme);
        Assert.Equal("access-token-1", profile.AuthParameter);
        Assert.Contains("application/json", profile.Accept, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SignInAsync_WithEmail_SkipsUsernameResolution()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson("/auth/v1/token?grant_type=password", TokenSuccessJson);
        handler.OnJson(ProfilePath, ProfileUserJson);

        WebAuthResult result = await service.SignInAsync("  iskolar1@pup.edu.ph ", "secret12");

        Assert.True(result.Succeeded);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal("/auth/v1/token?grant_type=password", handler.Requests[0].PathAndQuery);

        using JsonDocument body = JsonDocument.Parse(handler.Requests[0].Body!);
        Assert.Equal("iskolar1@pup.edu.ph", body.RootElement.GetProperty("email").GetString());
        Assert.Equal("iskolar1@pup.edu.ph", storage.Session!.Email);
    }

    [Fact]
    public async Task SignInAsync_WhenUsernameUnresolved_ReturnsInvalidCredentialsWithoutTokenCall()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson("/rest/v1/rpc/resolve_username_email", "null");

        WebAuthResult result = await service.SignInAsync("ghost", "secret12");

        Assert.False(result.Succeeded);
        Assert.Equal(WebAuthFailureReason.InvalidCredentials, result.Reason);
        Assert.Equal("Invalid username/email or password.", result.Message);
        Assert.Single(handler.Requests);
        Assert.Null(storage.Session);
    }

    [Fact]
    public async Task SignInAsync_WithInvalidCredentials_ReturnsGenericFailureWithoutRawPayload()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson("/auth/v1/token?grant_type=password", "{\"error_code\":\"invalid_credentials\",\"msg\":\"Invalid login credentials\"}", HttpStatusCode.BadRequest);

        WebAuthResult result = await service.SignInAsync("iskolar1@pup.edu.ph", "wrong-password");

        Assert.False(result.Succeeded);
        Assert.Equal(WebAuthFailureReason.InvalidCredentials, result.Reason);
        Assert.Equal("Invalid username/email or password.", result.Message);
        Assert.DoesNotContain("invalid_credentials", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(storage.Session);
    }

    [Fact]
    public async Task SignInAsync_WithUnconfirmedEmail_ReturnsEmailNotConfirmed()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, _) = CreateService();
        handler.OnJson(
            "/auth/v1/token?grant_type=password",
            "{\"error_code\":\"email_not_confirmed\",\"msg\":\"Email not confirmed\"}",
            HttpStatusCode.BadRequest);

        WebAuthResult result = await service.SignInAsync("iskolar1@pup.edu.ph", "secret12");

        Assert.False(result.Succeeded);
        Assert.Equal(WebAuthFailureReason.EmailNotConfirmed, result.Reason);
    }

    [Theory]
    [InlineData("ab", "student@pup.edu.ph", "secret12", "secret12")]
    [InlineData("Admin1", "student@pup.edu.ph", "secret12", "secret12")]
    [InlineData("student1", "not-an-email", "secret12", "secret12")]
    [InlineData("student1", "student@pup.edu.ph", "short", "short")]
    [InlineData("student1", "student@pup.edu.ph", "secret12", "secret13")]
    public async Task SignUpAsync_WithInvalidInput_ReturnsValidationFailureWithoutNetworkCall(
        string username,
        string email,
        string password,
        string confirmPassword)
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();

        WebAuthResult result = await service.SignUpAsync(username, email, password, confirmPassword);

        Assert.False(result.Succeeded);
        Assert.Equal(WebAuthFailureReason.ValidationFailed, result.Reason);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
        Assert.Empty(handler.Requests);
        Assert.Null(storage.Session);
    }

    [Fact]
    public async Task SignUpAsync_WithImmediateSession_PersistsNormalizedProfileAndNotifies()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson(
            "/auth/v1/signup",
            """
            {
              "access_token": "access-2",
              "refresh_token": "refresh-2",
              "expires_in": 3600,
              "expires_at": 1893456000,
              "user": { "id": "user-2", "email": "newbie@pup.edu.ph" }
            }
            """);
        handler.OnJson(
            "/rest/v1/profiles?id=eq.user-2&select=id,username,display_name,bio,role",
            """
            [
              { "id": "user-2", "username": "newbie", "display_name": "newbie", "bio": "", "role": "user" }
            ]
            """);

        int notifications = 0;
        service.SessionChanged += () => notifications++;

        WebAuthResult result = await service.SignUpAsync(" NewBie ", " newbie@pup.edu.ph ", "secret12", "secret12");

        Assert.True(result.Succeeded);
        Assert.False(result.RequiresEmailConfirmation);
        Assert.NotNull(result.Session);
        Assert.Equal("newbie", result.Session!.Username);
        Assert.Equal("newbie@pup.edu.ph", result.Session.Email);
        Assert.Equal("access-2", result.Session.AccessToken);
        Assert.Equal("refresh-2", result.Session.RefreshToken);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1893456000), result.Session.ExpiresAtUtc);
        Assert.Same(result.Session, storage.Session);
        Assert.Equal(1, notifications);

        RecordedRequest signUp = handler.Requests[0];
        Assert.Equal("/auth/v1/signup", signUp.PathAndQuery);
        Assert.Equal(AnonKey, signUp.ApiKey);
        using JsonDocument body = JsonDocument.Parse(signUp.Body!);
        Assert.Equal("newbie@pup.edu.ph", body.RootElement.GetProperty("email").GetString());
        Assert.Equal("secret12", body.RootElement.GetProperty("password").GetString());
        JsonElement data = body.RootElement.GetProperty("data");
        Assert.Equal("newbie", data.GetProperty("username").GetString());
        Assert.Equal("newbie", data.GetProperty("display_name").GetString());

        RecordedRequest profile = handler.Requests[1];
        Assert.Equal("Bearer", profile.AuthScheme);
        Assert.Equal("access-2", profile.AuthParameter);
    }

    [Fact]
    public async Task SignUpAsync_WhenEmailConfirmationRequired_DoesNotPersistSession()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson(
            "/auth/v1/signup",
            "{\"id\":\"user-3\",\"email\":\"newbie@pup.edu.ph\",\"identities\":[]}");

        int notifications = 0;
        service.SessionChanged += () => notifications++;

        WebAuthResult result = await service.SignUpAsync("newbie", "newbie@pup.edu.ph", "secret12", "secret12");

        Assert.True(result.Succeeded);
        Assert.True(result.RequiresEmailConfirmation);
        Assert.Null(result.Session);
        Assert.Contains("email", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(storage.Session);
        Assert.Single(handler.Requests);
        Assert.Equal(0, notifications);
    }

    [Fact]
    public async Task SignUpAsync_WithDuplicateEmail_MapsToDuplicateEmail()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson(
            "/auth/v1/signup",
            "{\"error_code\":\"user_already_exists\",\"msg\":\"User already registered\"}",
            HttpStatusCode.UnprocessableEntity);

        WebAuthResult result = await service.SignUpAsync("newbie", "newbie@pup.edu.ph", "secret12", "secret12");

        Assert.False(result.Succeeded);
        Assert.Equal(WebAuthFailureReason.DuplicateEmail, result.Reason);
        Assert.Null(storage.Session);
    }

    [Fact]
    public async Task SignUpAsync_WithDuplicateUsername_MapsDatabaseErrorToDuplicateUsername()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson(
            "/auth/v1/signup",
            "{\"code\":500,\"error_code\":\"unexpected_failure\",\"msg\":\"Database error saving new user\"}",
            HttpStatusCode.InternalServerError);

        WebAuthResult result = await service.SignUpAsync("newbie", "newbie@pup.edu.ph", "secret12", "secret12");

        Assert.False(result.Succeeded);
        Assert.Equal(WebAuthFailureReason.DuplicateUsername, result.Reason);
        Assert.Null(storage.Session);
    }

    [Fact]
    public async Task SignInAdminAsync_WithInvalidCode_FailsBeforeTokenRequest()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson("/rest/v1/rpc/verify_admin_code", "false");

        WebAuthResult result = await service.SignInAdminAsync("iskolar1", "secret12", "  wrong-code  ");

        Assert.False(result.Succeeded);
        Assert.Equal(WebAuthFailureReason.InvalidAdminCode, result.Reason);
        Assert.Equal("Invalid admin access code.", result.Message);
        Assert.Single(handler.Requests);
        Assert.Null(storage.Session);

        RecordedRequest verify = handler.Requests[0];
        Assert.Equal(HttpMethod.Post, verify.Method);
        Assert.Equal("/rest/v1/rpc/verify_admin_code", verify.PathAndQuery);
        Assert.Equal(AnonKey, verify.ApiKey);
        Assert.Equal("Bearer", verify.AuthScheme);
        Assert.Equal(AnonKey, verify.AuthParameter);
        using JsonDocument body = JsonDocument.Parse(verify.Body!);
        Assert.Equal("wrong-code", body.RootElement.GetProperty("p_code").GetString());
    }

    [Fact]
    public async Task SignInAdminAsync_ForNonAdminUser_VerifiesCodePromotesAndPersistsAdminSession()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson("/rest/v1/rpc/verify_admin_code", "true");
        handler.OnJson("/rest/v1/rpc/resolve_username_email", "\"iskolar1@pup.edu.ph\"");
        handler.OnJson("/auth/v1/token?grant_type=password", TokenSuccessJson);

        int profileRequests = 0;
        handler.On(
            request => request.PathAndQuery == ProfilePath,
            _ =>
            {
                profileRequests++;
                return JsonResponse(HttpStatusCode.OK, profileRequests == 1 ? ProfileUserJson : ProfileAdminJson);
            });
        handler.OnJson("/rest/v1/rpc/promote_to_admin", "true");

        int notifications = 0;
        service.SessionChanged += () => notifications++;

        WebAuthResult result = await service.SignInAdminAsync("iskolar1", "secret12", "  code-123  ");

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Session);
        Assert.Equal("admin", result.Session!.Role);
        Assert.Equal("user-1", result.Session.UserId);
        Assert.Same(result.Session, storage.Session);
        Assert.Equal(1, notifications);
        Assert.Equal(2, profileRequests);

        Assert.Equal(6, handler.Requests.Count);

        RecordedRequest verify = handler.Requests[0];
        using (JsonDocument body = JsonDocument.Parse(verify.Body!))
        {
            Assert.Equal("code-123", body.RootElement.GetProperty("p_code").GetString());
        }

        RecordedRequest promote = handler.Requests[4];
        Assert.Equal("/rest/v1/rpc/promote_to_admin", promote.PathAndQuery);
        Assert.Equal(AnonKey, promote.ApiKey);
        Assert.Equal("Bearer", promote.AuthScheme);
        Assert.Equal("access-token-1", promote.AuthParameter);
        using (JsonDocument body = JsonDocument.Parse(promote.Body!))
        {
            Assert.Equal("code-123", body.RootElement.GetProperty("p_code").GetString());
        }

        Assert.Equal(ProfilePath, handler.Requests[5].PathAndQuery);
    }

    [Fact]
    public async Task SignInAdminAsync_WhenPromotionRejected_LogsOutBestEffortWithoutPersisting()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        handler.OnJson("/rest/v1/rpc/verify_admin_code", "true");
        handler.OnJson("/rest/v1/rpc/resolve_username_email", "\"iskolar1@pup.edu.ph\"");
        handler.OnJson("/auth/v1/token?grant_type=password", TokenSuccessJson);
        handler.OnJson(ProfilePath, ProfileUserJson);
        handler.OnJson("/rest/v1/rpc/promote_to_admin", "false");
        handler.On(
            "/auth/v1/logout",
            _ => throw new HttpRequestException("Simulated offline logout"));

        WebAuthResult result = await service.SignInAdminAsync("iskolar1", "secret12", "code-123");

        Assert.False(result.Succeeded);
        Assert.Equal(WebAuthFailureReason.InvalidAdminCode, result.Reason);
        Assert.Null(storage.Session);
        Assert.Equal(6, handler.Requests.Count);
        Assert.Equal("/auth/v1/logout", handler.Requests[5].PathAndQuery);
    }

    [Fact]
    public async Task SignOutAsync_RevokesRemoteSessionAndClearsStorage()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        storage.Session = CreateStoredSession();
        handler.On("/auth/v1/logout", _ => new HttpResponseMessage(HttpStatusCode.NoContent));

        int notifications = 0;
        service.SessionChanged += () => notifications++;

        await service.SignOutAsync();

        Assert.Null(storage.Session);
        Assert.Equal(1, notifications);
        Assert.Single(handler.Requests);

        RecordedRequest logout = handler.Requests[0];
        Assert.Equal(HttpMethod.Post, logout.Method);
        Assert.Equal("/auth/v1/logout", logout.PathAndQuery);
        Assert.Equal(AnonKey, logout.ApiKey);
        Assert.Equal("Bearer", logout.AuthScheme);
        Assert.Equal("stored-access-token", logout.AuthParameter);
    }

    [Fact]
    public async Task SignOutAsync_WhenLogoutFails_StillClearsStorage()
    {
        (SupabaseAuthService service, StubHttpMessageHandler handler, InMemorySessionStorage storage) = CreateService();
        storage.Session = CreateStoredSession();
        handler.On("/auth/v1/logout", _ => throw new HttpRequestException("Network down"));

        int notifications = 0;
        service.SessionChanged += () => notifications++;

        await service.SignOutAsync();

        Assert.Null(storage.Session);
        Assert.Equal(1, notifications);
        Assert.Single(handler.Requests);
    }

    private static AuthSession CreateStoredSession() => new()
    {
        UserId = "user-1",
        Username = "iskolar1",
        Email = "iskolar1@pup.edu.ph",
        DisplayName = "iskolar1",
        Role = "user",
        AccessToken = "stored-access-token",
        RefreshToken = "stored-refresh-token",
        ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(1)
    };

    private static (SupabaseAuthService Service, StubHttpMessageHandler Handler, InMemorySessionStorage Storage) CreateService(
        bool configured = true,
        SupabaseOptions? options = null)
    {
        StubHttpMessageHandler handler = new();
        HttpClient httpClient = new(handler);
        SupabaseOptions resolvedOptions = options ?? (configured
            ? new SupabaseOptions { Url = BaseUrl, AnonKey = AnonKey }
            : new SupabaseOptions());
        InMemorySessionStorage storage = new();
        SupabaseAuthService service = new(httpClient, resolvedOptions, storage);
        return (service, handler, storage);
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

    private sealed record RecordedRequest(
        HttpMethod Method,
        string PathAndQuery,
        string? Body,
        string? ApiKey,
        string? AuthScheme,
        string? AuthParameter,
        string Accept);

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly List<(Func<RecordedRequest, bool> Matcher, Func<RecordedRequest, HttpResponseMessage> Responder)> _routes = [];

        public List<RecordedRequest> Requests { get; } = [];

        public StubHttpMessageHandler On(string pathAndQuery, Func<RecordedRequest, HttpResponseMessage> responder)
        {
            _routes.Add((
                request => string.Equals(request.PathAndQuery, pathAndQuery, StringComparison.Ordinal),
                responder));
            return this;
        }

        public StubHttpMessageHandler On(Func<RecordedRequest, bool> matcher, Func<RecordedRequest, HttpResponseMessage> responder)
        {
            _routes.Add((matcher, responder));
            return this;
        }

        public StubHttpMessageHandler OnJson(string pathAndQuery, string json, HttpStatusCode status = HttpStatusCode.OK) =>
            On(pathAndQuery, _ => JsonResponse(status, json));

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string? body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            string? apiKey = request.Headers.TryGetValues("apikey", out IEnumerable<string>? apiKeyValues)
                ? string.Join(",", apiKeyValues)
                : null;

            RecordedRequest recorded = new(
                request.Method,
                request.RequestUri?.PathAndQuery ?? string.Empty,
                body,
                apiKey,
                request.Headers.Authorization?.Scheme,
                request.Headers.Authorization?.Parameter,
                request.Headers.Accept.ToString());

            Requests.Add(recorded);

            foreach ((Func<RecordedRequest, bool> matcher, Func<RecordedRequest, HttpResponseMessage> responder) in _routes)
            {
                if (matcher(recorded))
                {
                    return responder(recorded);
                }
            }

            throw new InvalidOperationException($"No stub route matched {recorded.Method} {recorded.PathAndQuery}.");
        }
    }
}
