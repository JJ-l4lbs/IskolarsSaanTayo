using System.Text.Json.Serialization;

namespace IskolarsSaanTayo.Web.Services.Auth;

/// <summary>
/// Why an authentication attempt failed. Mapped to distinct UI copy by the
/// auth screens without leaking raw Supabase payloads.
/// </summary>
public enum WebAuthFailureReason
{
    None = 0,
    NotConfigured,
    ValidationFailed,
    InvalidCredentials,
    EmailNotConfirmed,
    DuplicateEmail,
    DuplicateUsername,
    InvalidAdminCode,
    NetworkError,
    Unknown
}

/// <summary>
/// The persisted Supabase session. Property names are explicit so IL trimming
/// in Release Blazor WebAssembly publishes never breaks serialization.
/// </summary>
public sealed class AuthSession
{
    [JsonPropertyName("user_id")]
    public string UserId { get; set; } = string.Empty;

    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = "user";

    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; } = string.Empty;

    [JsonPropertyName("expires_at_utc")]
    public DateTimeOffset ExpiresAtUtc { get; set; }
}

/// <summary>
/// Row shape returned from <c>public.profiles</c> via PostgREST.
/// </summary>
public sealed class UserProfileDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("bio")]
    public string Bio { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = "user";
}

/// <summary>
/// Outcome of a sign-in, sign-up, or admin sign-in attempt.
/// </summary>
public sealed class WebAuthResult
{
    private WebAuthResult()
    {
    }

    public bool Succeeded { get; private init; }

    public bool RequiresEmailConfirmation { get; private init; }

    public WebAuthFailureReason Reason { get; private init; }

    public string Message { get; private init; } = string.Empty;

    public AuthSession? Session { get; private init; }

    public static WebAuthResult Success(AuthSession session) => new()
    {
        Succeeded = true,
        Reason = WebAuthFailureReason.None,
        Message = string.Empty,
        Session = session
    };

    public static WebAuthResult EmailConfirmationRequired(string message) => new()
    {
        Succeeded = true,
        RequiresEmailConfirmation = true,
        Reason = WebAuthFailureReason.None,
        Message = message
    };

    public static WebAuthResult Failure(WebAuthFailureReason reason, string message) => new()
    {
        Succeeded = false,
        Reason = reason,
        Message = message
    };
}

internal sealed class ResolveUsernameEmailRequest
{
    [JsonPropertyName("p_username")]
    public string Username { get; init; } = string.Empty;
}

internal sealed class AdminCodeRequest
{
    [JsonPropertyName("p_code")]
    public string Code { get; init; } = string.Empty;
}

internal sealed class PasswordGrantRequest
{
    [JsonPropertyName("email")]
    public string Email { get; init; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; init; } = string.Empty;
}

internal sealed class RefreshTokenGrantRequest
{
    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; init; } = string.Empty;
}

internal sealed class SignUpRequest
{
    [JsonPropertyName("email")]
    public string Email { get; init; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; init; } = string.Empty;

    [JsonPropertyName("data")]
    public SignUpMetadata Data { get; init; } = new();
}

internal sealed class SignUpMetadata
{
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    [JsonPropertyName("display_name")]
    public string DisplayName { get; init; } = string.Empty;
}

internal sealed class AuthUserDto
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }
}

internal sealed class TokenResponse
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; set; }

    [JsonPropertyName("expires_in")]
    public int? ExpiresIn { get; set; }

    [JsonPropertyName("expires_at")]
    public long? ExpiresAt { get; set; }

    [JsonPropertyName("user")]
    public AuthUserDto? User { get; set; }
}

/// <summary>
/// Union of the two GoTrue signup response shapes: a direct user object when
/// email confirmation is required, or a session payload (with
/// <c>access_token</c>) when the user is signed in immediately.
/// </summary>
internal sealed class SignUpResponse
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; set; }

    [JsonPropertyName("expires_in")]
    public int? ExpiresIn { get; set; }

    [JsonPropertyName("expires_at")]
    public long? ExpiresAt { get; set; }

    [JsonPropertyName("user")]
    public AuthUserDto? User { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }
}

internal sealed class AuthErrorResponse
{
    [JsonPropertyName("error_code")]
    public string? ErrorCode { get; set; }

    [JsonPropertyName("msg")]
    public string? Message { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("error_description")]
    public string? ErrorDescription { get; set; }

    [JsonPropertyName("message")]
    public string? MessageAlternate { get; set; }

    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; set; }

    [JsonIgnore]
    public string CombinedText =>
        string.Join(
            " ",
            new[] { ErrorCode, Message, Error, ErrorDescription, MessageAlternate, ErrorMessage }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
}
