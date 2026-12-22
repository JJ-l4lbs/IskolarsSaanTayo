using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using IskolarsSaanTayo.Validation;

namespace IskolarsSaanTayo.Web.Services.Auth;

/// <summary>
/// Calls Supabase GoTrue and PostgREST directly with <see cref="HttpClient"/>
/// and explicit <c>System.Net.Http.Json</c> DTOs so Blazor WebAssembly IL
/// trimming never breaks (de)serialization.
/// </summary>
public sealed class SupabaseAuthService : ISupabaseAuthService
{
    private const int DefaultExpiresInSeconds = 3600;
    private const string AdminRole = "admin";
    private const string InvalidAdminCodeMessage = "Invalid admin access code.";
    private const string NotConfiguredMessage = "Supabase authentication is not configured for this environment.";
    private const string NetworkFailureMessage = "Unable to reach the authentication service. Check your connection and try again.";
    private const string TimeoutFailureMessage = "The authentication request timed out. Please try again.";
    private const string ProfileFailureMessage = "Unable to load your profile. Please try again.";
    private const string SignInIncompleteMessage = "Unable to complete sign in. Please try again.";

    private readonly HttpClient _httpClient;
    private readonly SupabaseOptions _options;
    private readonly ISessionStorage _sessionStorage;

    public SupabaseAuthService(
        HttpClient httpClient,
        SupabaseOptions options,
        ISessionStorage sessionStorage)
    {
        _httpClient = httpClient;
        _options = options;
        _sessionStorage = sessionStorage;
    }

    public bool IsConfigured => _options.IsConfigured;

    public event Action? SessionChanged;

    public async Task<WebAuthResult> SignInAsync(
        string identifier,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return NotConfiguredFailure();
        }

        if (string.IsNullOrWhiteSpace(identifier))
        {
            return WebAuthResult.Failure(WebAuthFailureReason.ValidationFailed, "Enter your username or email.");
        }

        if (!PasswordValidator.IsValid(password))
        {
            return WebAuthResult.Failure(WebAuthFailureReason.ValidationFailed, "Enter your password.");
        }

        try
        {
            string? email = await ResolveEmailAsync(identifier, cancellationToken);
            if (string.IsNullOrWhiteSpace(email))
            {
                return InvalidCredentialsFailure();
            }

            (TokenResponse? token, WebAuthResult? error) = await RequestPasswordGrantAsync(email, password, cancellationToken);
            if (error is not null)
            {
                return error;
            }

            return await CompleteSignInAsync(token!, email, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return NetworkFailure();
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return TimeoutFailure();
        }
    }

    public async Task<WebAuthResult> SignUpAsync(
        string username,
        string email,
        string password,
        string confirmPassword,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return NotConfiguredFailure();
        }

        string? validationMessage = ValidateSignUpInput(username, email, password, confirmPassword);
        if (validationMessage is not null)
        {
            return WebAuthResult.Failure(WebAuthFailureReason.ValidationFailed, validationMessage);
        }

        string normalizedUsername = UsernameValidator.Normalize(username) ?? username.Trim().ToLowerInvariant();
        string trimmedEmail = email.Trim();

        try
        {
            using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "/auth/v1/signup", bearerToken: null);
            request.Content = JsonContent.Create(new SignUpRequest
            {
                Email = trimmedEmail,
                Password = password,
                Data = new SignUpMetadata
                {
                    Username = normalizedUsername,
                    DisplayName = normalizedUsername
                }
            });

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return MapSignUpError(await TryReadErrorAsync(response, cancellationToken));
            }

            SignUpResponse? signUp = await TryReadJsonAsync<SignUpResponse>(response, cancellationToken);
            if (signUp is null)
            {
                return WebAuthResult.Failure(
                    WebAuthFailureReason.Unknown,
                    "Unable to create your account right now. Please try again.");
            }

            if (string.IsNullOrWhiteSpace(signUp.AccessToken))
            {
                return WebAuthResult.EmailConfirmationRequired(
                    "Account created. Check your email inbox and confirm your address before signing in.");
            }

            TokenResponse token = new()
            {
                AccessToken = signUp.AccessToken,
                RefreshToken = signUp.RefreshToken,
                ExpiresIn = signUp.ExpiresIn,
                ExpiresAt = signUp.ExpiresAt,
                User = signUp.User ?? new AuthUserDto { Id = signUp.Id, Email = signUp.Email }
            };

            return await CompleteSignInAsync(token, trimmedEmail, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return NetworkFailure();
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return TimeoutFailure();
        }
    }

    public async Task<WebAuthResult> SignInAdminAsync(
        string identifier,
        string password,
        string adminCode,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return NotConfiguredFailure();
        }

        if (string.IsNullOrWhiteSpace(identifier))
        {
            return WebAuthResult.Failure(WebAuthFailureReason.ValidationFailed, "Enter your username or email.");
        }

        if (!PasswordValidator.IsValid(password))
        {
            return WebAuthResult.Failure(WebAuthFailureReason.ValidationFailed, "Enter your password.");
        }

        if (string.IsNullOrWhiteSpace(adminCode))
        {
            return WebAuthResult.Failure(WebAuthFailureReason.InvalidAdminCode, InvalidAdminCodeMessage);
        }

        string trimmedCode = adminCode.Trim();

        try
        {
            bool? codeValid = await VerifyAdminCodeAsync(trimmedCode, cancellationToken);
            if (codeValid is null)
            {
                return WebAuthResult.Failure(
                    WebAuthFailureReason.Unknown,
                    "Unable to verify the admin access code right now. Please try again.");
            }

            if (codeValid == false)
            {
                return WebAuthResult.Failure(WebAuthFailureReason.InvalidAdminCode, InvalidAdminCodeMessage);
            }

            string? email = await ResolveEmailAsync(identifier, cancellationToken);
            if (string.IsNullOrWhiteSpace(email))
            {
                return InvalidCredentialsFailure();
            }

            (TokenResponse? token, WebAuthResult? error) = await RequestPasswordGrantAsync(email, password, cancellationToken);
            if (error is not null)
            {
                return error;
            }

            string userId = token!.User?.Id ?? string.Empty;
            string accessToken = token.AccessToken ?? string.Empty;
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(accessToken))
            {
                return WebAuthResult.Failure(WebAuthFailureReason.Unknown, SignInIncompleteMessage);
            }

            UserProfileDto? profile = await GetProfileAsync(userId, accessToken, cancellationToken);
            if (profile is null)
            {
                return WebAuthResult.Failure(WebAuthFailureReason.Unknown, ProfileFailureMessage);
            }

            if (!IsAdminRole(profile.Role))
            {
                bool? promoted = await PromoteToAdminAsync(trimmedCode, accessToken, cancellationToken);
                if (promoted is null)
                {
                    await SignOutRemoteAsync(accessToken, cancellationToken);
                    return WebAuthResult.Failure(
                        WebAuthFailureReason.Unknown,
                        "Unable to promote your account to admin right now. Please try again.");
                }

                if (promoted == false)
                {
                    await SignOutRemoteAsync(accessToken, cancellationToken);
                    return WebAuthResult.Failure(WebAuthFailureReason.InvalidAdminCode, InvalidAdminCodeMessage);
                }

                UserProfileDto? promotedProfile = await GetProfileAsync(userId, accessToken, cancellationToken);
                if (promotedProfile is not null)
                {
                    profile = promotedProfile;
                }

                if (!IsAdminRole(profile.Role))
                {
                    profile.Role = AdminRole;
                }
            }

            AuthSession session = BuildSession(token, profile, existing: null, fallbackEmail: email, fallbackRefreshToken: null);
            await PersistSessionAsync(session, cancellationToken);
            return WebAuthResult.Success(session);
        }
        catch (HttpRequestException)
        {
            return NetworkFailure();
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return TimeoutFailure();
        }
    }

    public async Task<AuthSession?> RefreshSessionAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        try
        {
            AuthSession? existing = await _sessionStorage.GetSessionAsync(cancellationToken);

            using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "/auth/v1/token?grant_type=refresh_token", bearerToken: null);
            request.Content = JsonContent.Create(new RefreshTokenGrantRequest { RefreshToken = refreshToken });

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            TokenResponse? token = await TryReadJsonAsync<TokenResponse>(response, cancellationToken);
            if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
            {
                return null;
            }

            string userId = FirstNonEmpty(token.User?.Id, existing?.UserId);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            UserProfileDto? profile = await GetProfileAsync(userId, token.AccessToken, cancellationToken);
            if (profile is null)
            {
                return null;
            }

            AuthSession refreshed = BuildSession(token, profile, existing, fallbackEmail: null, fallbackRefreshToken: refreshToken);
            await _sessionStorage.SetSessionAsync(refreshed, cancellationToken);
            return refreshed;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        AuthSession? session = await _sessionStorage.GetSessionAsync(cancellationToken);

        if (session is not null && !string.IsNullOrWhiteSpace(session.AccessToken) && IsConfigured)
        {
            await SignOutRemoteAsync(session.AccessToken, cancellationToken);
        }

        await _sessionStorage.ClearSessionAsync(cancellationToken);
        RaiseSessionChanged();
    }

    private async Task<WebAuthResult> CompleteSignInAsync(
        TokenResponse token,
        string? fallbackEmail,
        CancellationToken cancellationToken)
    {
        string userId = token.User?.Id ?? string.Empty;
        string accessToken = token.AccessToken ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(accessToken))
        {
            return WebAuthResult.Failure(WebAuthFailureReason.Unknown, SignInIncompleteMessage);
        }

        UserProfileDto? profile = await GetProfileAsync(userId, accessToken, cancellationToken);
        if (profile is null)
        {
            return WebAuthResult.Failure(WebAuthFailureReason.Unknown, ProfileFailureMessage);
        }

        AuthSession session = BuildSession(token, profile, existing: null, fallbackEmail, fallbackRefreshToken: null);
        await PersistSessionAsync(session, cancellationToken);
        return WebAuthResult.Success(session);
    }

    private async Task<string?> ResolveEmailAsync(string identifier, CancellationToken cancellationToken)
    {
        string trimmed = identifier.Trim();
        if (trimmed.Contains('@', StringComparison.Ordinal))
        {
            return trimmed;
        }

        using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "/rest/v1/rpc/resolve_username_email", _options.AnonKey);
        request.Content = JsonContent.Create(new ResolveUsernameEmailRequest { Username = trimmed });

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        string? resolved = await TryReadJsonAsync<string>(response, cancellationToken);
        return string.IsNullOrWhiteSpace(resolved) ? null : resolved.Trim();
    }

    private async Task<(TokenResponse? Token, WebAuthResult? Error)> RequestPasswordGrantAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "/auth/v1/token?grant_type=password", bearerToken: null);
        request.Content = JsonContent.Create(new PasswordGrantRequest { Email = email, Password = password });

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return (null, MapTokenError(await TryReadErrorAsync(response, cancellationToken)));
        }

        TokenResponse? token = await TryReadJsonAsync<TokenResponse>(response, cancellationToken);
        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            return (null, InvalidCredentialsFailure());
        }

        return (token, null);
    }

    private async Task<bool?> VerifyAdminCodeAsync(string adminCode, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "/rest/v1/rpc/verify_admin_code", _options.AnonKey);
        request.Content = JsonContent.Create(new AdminCodeRequest { Code = adminCode });

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await TryReadBooleanAsync(response, cancellationToken);
    }

    private async Task<bool?> PromoteToAdminAsync(string adminCode, string accessToken, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "/rest/v1/rpc/promote_to_admin", accessToken);
        request.Content = JsonContent.Create(new AdminCodeRequest { Code = adminCode });

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await TryReadBooleanAsync(response, cancellationToken);
    }

    private async Task<UserProfileDto?> GetProfileAsync(string userId, string accessToken, CancellationToken cancellationToken)
    {
        string escapedUserId = Uri.EscapeDataString(userId);
        string path = $"/rest/v1/profiles?id=eq.{escapedUserId}&select=id,username,display_name,bio,role";

        using HttpRequestMessage request = CreateRequest(HttpMethod.Get, path, accessToken);
        request.Headers.Accept.ParseAdd("application/json");

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        List<UserProfileDto>? profiles = await TryReadJsonAsync<List<UserProfileDto>>(response, cancellationToken);
        return profiles is { Count: > 0 } ? profiles[0] : null;
    }

    private async Task SignOutRemoteAsync(string accessToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken) || !IsConfigured)
        {
            return;
        }

        try
        {
            using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "/auth/v1/logout", accessToken);
            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            // Logout is best effort: local session state is still cleared.
        }
        catch (TaskCanceledException)
        {
            // Timeout while revoking the remote session; local cleanup continues.
        }
    }

    private async Task PersistSessionAsync(AuthSession session, CancellationToken cancellationToken)
    {
        await _sessionStorage.SetSessionAsync(session, cancellationToken);
        RaiseSessionChanged();
    }

    private void RaiseSessionChanged()
    {
        SessionChanged?.Invoke();
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string relativePath, string? bearerToken)
    {
        string baseUrl = _options.Url.TrimEnd('/');
        HttpRequestMessage request = new(method, new Uri($"{baseUrl}{relativePath}"));
        request.Headers.TryAddWithoutValidation("apikey", _options.AnonKey);

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        return request;
    }

    private static AuthSession BuildSession(
        TokenResponse token,
        UserProfileDto profile,
        AuthSession? existing,
        string? fallbackEmail,
        string? fallbackRefreshToken)
    {
        string username = FirstNonEmpty(profile.Username, existing?.Username);
        string displayName = FirstNonEmpty(profile.DisplayName, username, existing?.DisplayName);

        return new AuthSession
        {
            UserId = FirstNonEmpty(profile.Id, token.User?.Id, existing?.UserId),
            Username = username,
            Email = FirstNonEmpty(token.User?.Email, existing?.Email, fallbackEmail),
            DisplayName = displayName,
            Role = FirstNonEmpty(profile.Role, existing?.Role, "user"),
            AccessToken = token.AccessToken ?? string.Empty,
            RefreshToken = FirstNonEmpty(token.RefreshToken, existing?.RefreshToken, fallbackRefreshToken),
            ExpiresAtUtc = ResolveExpiry(token)
        };
    }

    private static DateTimeOffset ResolveExpiry(TokenResponse token)
    {
        if (token.ExpiresAt is long expiresAt && expiresAt > 0)
        {
            return DateTimeOffset.FromUnixTimeSeconds(expiresAt);
        }

        int expiresIn = token.ExpiresIn is int seconds && seconds > 0 ? seconds : DefaultExpiresInSeconds;
        return DateTimeOffset.UtcNow.AddSeconds(expiresIn);
    }

    private static string? ValidateSignUpInput(string username, string email, string password, string confirmPassword)
    {
        if (!UsernameValidator.IsValid(username))
        {
            return "Username must be 3–8 letters or numbers and start with a letter.";
        }

        if (!EmailValidator.IsValid(email))
        {
            return "Enter a valid email address.";
        }

        if (!PasswordValidator.IsValid(password) || password.Trim().Length < 6)
        {
            return "Password must be at least 6 characters.";
        }

        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            return "Passwords do not match.";
        }

        return null;
    }

    private static WebAuthResult MapTokenError(AuthErrorResponse? error)
    {
        string text = error?.CombinedText ?? string.Empty;

        if (text.Contains("email_not_confirmed", StringComparison.OrdinalIgnoreCase)
            || text.Contains("email not confirmed", StringComparison.OrdinalIgnoreCase))
        {
            return WebAuthResult.Failure(
                WebAuthFailureReason.EmailNotConfirmed,
                "Confirm your email address before signing in.");
        }

        return InvalidCredentialsFailure();
    }

    private static WebAuthResult MapSignUpError(AuthErrorResponse? error)
    {
        string text = error?.CombinedText ?? string.Empty;

        if (text.Contains("user_already_exists", StringComparison.OrdinalIgnoreCase)
            || text.Contains("already registered", StringComparison.OrdinalIgnoreCase))
        {
            return WebAuthResult.Failure(
                WebAuthFailureReason.DuplicateEmail,
                "An account with this email already exists. Try logging in instead.");
        }

        if (text.Contains("23505", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Database error saving new user", StringComparison.OrdinalIgnoreCase)
            || text.Contains("profiles_username_lower_uidx", StringComparison.OrdinalIgnoreCase))
        {
            return WebAuthResult.Failure(
                WebAuthFailureReason.DuplicateUsername,
                "That username is already taken. Please choose another.");
        }

        if (text.Contains("weak_password", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Password should be at least", StringComparison.OrdinalIgnoreCase))
        {
            return WebAuthResult.Failure(
                WebAuthFailureReason.ValidationFailed,
                "Password must be at least 6 characters.");
        }

        if (text.Contains("email_address_invalid", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Unable to validate email address", StringComparison.OrdinalIgnoreCase))
        {
            return WebAuthResult.Failure(
                WebAuthFailureReason.ValidationFailed,
                "Enter a valid email address.");
        }

        return WebAuthResult.Failure(
            WebAuthFailureReason.Unknown,
            "Unable to create your account right now. Please try again.");
    }

    private static async Task<T?> TryReadJsonAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    private static async Task<AuthErrorResponse?> TryReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        return await TryReadJsonAsync<AuthErrorResponse>(response, cancellationToken);
    }

    private static async Task<bool?> TryReadBooleanAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => null
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (string? value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }

    private static bool IsAdminRole(string? role) =>
        string.Equals(role, AdminRole, StringComparison.OrdinalIgnoreCase);

    private static WebAuthResult NotConfiguredFailure() =>
        WebAuthResult.Failure(WebAuthFailureReason.NotConfigured, NotConfiguredMessage);

    private static WebAuthResult InvalidCredentialsFailure() =>
        WebAuthResult.Failure(WebAuthFailureReason.InvalidCredentials, "Invalid username/email or password.");

    private static WebAuthResult NetworkFailure() =>
        WebAuthResult.Failure(WebAuthFailureReason.NetworkError, NetworkFailureMessage);

    private static WebAuthResult TimeoutFailure() =>
        WebAuthResult.Failure(WebAuthFailureReason.NetworkError, TimeoutFailureMessage);
}
