using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IskolarsSaanTayo.Web.Services.Auth;

namespace IskolarsSaanTayo.Web.Services.Profile;

/// <summary>
/// Calls Supabase PostgREST endpoints for <c>public.profiles</c> and
/// <c>public.place_ratings</c> using explicit <c>[JsonPropertyName]</c> DTOs so
/// Blazor WebAssembly IL trimming never breaks serialization.
/// </summary>
public sealed class SupabaseProfileService : IProfileService
{
    public const int MaxDisplayNameLength = 80;
    public const int MaxBioLength = 300;

    private const int RefreshWindowSeconds = 60;

    private const string NotConfiguredMessage = "Profile service is unavailable because Supabase is not configured for this environment.";
    private const string AuthRequiredMessage = "Sign in to view and manage your profile.";
    private const string ValidationMessage = "Display name must be 80 characters or fewer and bio must be 300 characters or fewer.";
    private const string NotFoundMessage = "Your profile could not be found.";
    private const string NetworkFailureMessage = "Unable to reach the profile service. Check your connection and try again.";
    private const string TimeoutFailureMessage = "The profile request took too long. Please try again.";
    private const string ServerFailureMessage = "The profile service returned an unexpected response. Please try again.";

    private readonly HttpClient _httpClient;
    private readonly SupabaseOptions _options;
    private readonly ISessionStorage _sessionStorage;
    private readonly ISupabaseAuthService _authService;

    public SupabaseProfileService(
        HttpClient httpClient,
        SupabaseOptions options,
        ISessionStorage sessionStorage,
        ISupabaseAuthService authService)
    {
        _httpClient = httpClient;
        _options = options;
        _sessionStorage = sessionStorage;
        _authService = authService;
    }

    public bool IsConfigured => _options.IsConfigured;

    public async Task<ProfileLoadResult> GetCurrentProfileAsync(CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return ProfileLoadResult.Failure(ProfileFailureReason.NotConfigured, NotConfiguredMessage);
        }

        try
        {
            AuthSession? session = await GetValidSessionAsync(cancellationToken);
            if (session is null
                || string.IsNullOrWhiteSpace(session.AccessToken)
                || string.IsNullOrWhiteSpace(session.UserId))
            {
                return ProfileLoadResult.Failure(ProfileFailureReason.AuthRequired, AuthRequiredMessage);
            }

            string path = $"/rest/v1/profiles?id=eq.{Uri.EscapeDataString(session.UserId)}&select=id,username,display_name,bio,role";
            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return ProfileLoadResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
            ApplyHeaders(request, session.AccessToken);

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? ProfileLoadResult.Failure(ProfileFailureReason.AuthRequired, AuthRequiredMessage)
                    : ProfileLoadResult.Failure(
                        ProfileFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            List<ProfileRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<ProfileRowDto>>(cancellationToken);

            if (rows is null)
            {
                return ProfileLoadResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
            }

            ProfileRowDto? row = rows.FirstOrDefault(r => r is not null);
            if (row is null)
            {
                return ProfileLoadResult.Failure(ProfileFailureReason.NotFound, NotFoundMessage);
            }

            return ProfileLoadResult.Success(MapProfile(row, session.Email));
        }
        catch (HttpRequestException)
        {
            return ProfileLoadResult.Failure(ProfileFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ProfileLoadResult.Failure(ProfileFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return ProfileLoadResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return ProfileLoadResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<ProfileUpdateResult> UpdateProfileAsync(
        string? displayName,
        string? bio,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return ProfileUpdateResult.Failure(ProfileFailureReason.NotConfigured, NotConfiguredMessage);
        }

        string trimmedDisplayName = (displayName ?? string.Empty).Trim();
        string trimmedBio = (bio ?? string.Empty).Trim();

        if (trimmedDisplayName.Length > MaxDisplayNameLength || trimmedBio.Length > MaxBioLength)
        {
            return ProfileUpdateResult.Failure(ProfileFailureReason.ValidationFailed, ValidationMessage);
        }

        try
        {
            AuthSession? session = await GetValidSessionAsync(cancellationToken);
            if (session is null
                || string.IsNullOrWhiteSpace(session.AccessToken)
                || string.IsNullOrWhiteSpace(session.UserId))
            {
                return ProfileUpdateResult.Failure(ProfileFailureReason.AuthRequired, AuthRequiredMessage);
            }

            string path = $"/rest/v1/profiles?id=eq.{Uri.EscapeDataString(session.UserId)}";
            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return ProfileUpdateResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Patch, requestUri);
            ApplyHeaders(request, session.AccessToken);
            request.Headers.TryAddWithoutValidation("Prefer", "return=representation");
            request.Content = JsonContent.Create(new ProfilePatchRequest
            {
                DisplayName = trimmedDisplayName,
                Bio = trimmedBio
            });

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? ProfileUpdateResult.Failure(ProfileFailureReason.AuthRequired, AuthRequiredMessage)
                    : ProfileUpdateResult.Failure(
                        ProfileFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            List<ProfileRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<ProfileRowDto>>(cancellationToken);

            if (rows is null)
            {
                return ProfileUpdateResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
            }

            ProfileRowDto? row = rows.FirstOrDefault(r => r is not null);
            if (row is null)
            {
                return ProfileUpdateResult.Failure(ProfileFailureReason.NotFound, NotFoundMessage);
            }

            UserProfileItem updated = MapProfile(row, session.Email);
            session.DisplayName = updated.DisplayName;
            await _sessionStorage.SetSessionAsync(session, cancellationToken);

            return ProfileUpdateResult.Success(updated);
        }
        catch (HttpRequestException)
        {
            return ProfileUpdateResult.Failure(ProfileFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ProfileUpdateResult.Failure(ProfileFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return ProfileUpdateResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return ProfileUpdateResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<UserReviewsLoadResult> GetMyReviewsAsync(CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return UserReviewsLoadResult.Failure(ProfileFailureReason.NotConfigured, NotConfiguredMessage);
        }

        try
        {
            AuthSession? session = await GetValidSessionAsync(cancellationToken);
            if (session is null
                || string.IsNullOrWhiteSpace(session.AccessToken)
                || string.IsNullOrWhiteSpace(session.UserId))
            {
                return UserReviewsLoadResult.Failure(ProfileFailureReason.AuthRequired, AuthRequiredMessage);
            }

            string path =
                $"/rest/v1/place_ratings?user_id=eq.{Uri.EscapeDataString(session.UserId)}&select=id,place_id,user_id,stars,comment,created_at,updated_at,places(name,category)&order=updated_at.desc";
            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return UserReviewsLoadResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
            ApplyHeaders(request, session.AccessToken);

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? UserReviewsLoadResult.Failure(ProfileFailureReason.AuthRequired, AuthRequiredMessage)
                    : UserReviewsLoadResult.Failure(
                        ProfileFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            List<UserReviewRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<UserReviewRowDto>>(cancellationToken);

            if (rows is null)
            {
                return UserReviewsLoadResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
            }

            List<UserReviewItem> reviews = new(rows.Count);
            foreach (UserReviewRowDto row in rows)
            {
                if (row is not null)
                {
                    reviews.Add(MapReview(row));
                }
            }

            return UserReviewsLoadResult.Success(reviews);
        }
        catch (HttpRequestException)
        {
            return UserReviewsLoadResult.Failure(ProfileFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return UserReviewsLoadResult.Failure(ProfileFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return UserReviewsLoadResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return UserReviewsLoadResult.Failure(ProfileFailureReason.ServerError, ServerFailureMessage);
        }
    }

    private async Task<AuthSession?> GetValidSessionAsync(CancellationToken cancellationToken)
    {
        AuthSession? session = await _sessionStorage.GetSessionAsync(cancellationToken);

        if (session is null
            || string.IsNullOrWhiteSpace(session.AccessToken)
            || string.IsNullOrWhiteSpace(session.UserId))
        {
            return null;
        }

        if (session.ExpiresAtUtc <= DateTimeOffset.UtcNow.AddSeconds(RefreshWindowSeconds))
        {
            if (string.IsNullOrWhiteSpace(session.RefreshToken))
            {
                return null;
            }

            AuthSession? refreshed = await _authService.RefreshSessionAsync(session.RefreshToken, cancellationToken);
            return refreshed is not null
                && !string.IsNullOrWhiteSpace(refreshed.AccessToken)
                && !string.IsNullOrWhiteSpace(refreshed.UserId)
                ? refreshed
                : null;
        }

        return session;
    }

    private bool TryCreateRequestUri(string path, out Uri? requestUri) =>
        Uri.TryCreate($"{_options.Url.TrimEnd('/')}{path}", UriKind.Absolute, out requestUri);

    private void ApplyHeaders(HttpRequestMessage request, string bearerToken)
    {
        request.Headers.TryAddWithoutValidation("apikey", _options.AnonKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        request.Headers.Accept.ParseAdd("application/json");
    }

    private static UserProfileItem MapProfile(ProfileRowDto row, string sessionEmail) => new(
        Id: row.Id?.Trim() ?? string.Empty,
        Username: row.Username?.Trim() ?? string.Empty,
        Email: sessionEmail?.Trim() ?? string.Empty,
        DisplayName: row.DisplayName?.Trim() ?? string.Empty,
        Bio: row.Bio?.Trim() ?? string.Empty,
        Role: string.IsNullOrWhiteSpace(row.Role) ? "user" : row.Role.Trim());

    private static UserReviewItem MapReview(UserReviewRowDto row) => new(
        Id: row.Id?.Trim() ?? string.Empty,
        PlaceId: row.PlaceId?.Trim() ?? string.Empty,
        PlaceName: row.Places?.Name?.Trim() ?? string.Empty,
        PlaceCategory: row.Places?.Category?.Trim() ?? string.Empty,
        Stars: row.Stars ?? 0,
        Comment: row.Comment ?? string.Empty,
        CreatedAt: row.CreatedAt ?? default,
        UpdatedAt: row.UpdatedAt ?? default);

    private sealed class ProfileRowDto
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("username")]
        public string? Username { get; set; }

        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }

        [JsonPropertyName("bio")]
        public string? Bio { get; set; }

        [JsonPropertyName("role")]
        public string? Role { get; set; }
    }

    private sealed class ProfilePatchRequest
    {
        [JsonPropertyName("display_name")]
        public string DisplayName { get; init; } = string.Empty;

        [JsonPropertyName("bio")]
        public string Bio { get; init; } = string.Empty;
    }

    private sealed class UserReviewRowDto
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("place_id")]
        public string? PlaceId { get; set; }

        [JsonPropertyName("user_id")]
        public string? UserId { get; set; }

        [JsonPropertyName("stars")]
        public int? Stars { get; set; }

        [JsonPropertyName("comment")]
        public string? Comment { get; set; }

        [JsonPropertyName("created_at")]
        public DateTimeOffset? CreatedAt { get; set; }

        [JsonPropertyName("updated_at")]
        public DateTimeOffset? UpdatedAt { get; set; }

        [JsonPropertyName("places")]
        public EmbeddedPlaceDto? Places { get; set; }
    }

    private sealed class EmbeddedPlaceDto
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("category")]
        public string? Category { get; set; }
    }
}
