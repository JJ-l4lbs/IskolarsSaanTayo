using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IskolarsSaanTayo.Web.Services.Auth;

namespace IskolarsSaanTayo.Web.Services.Places;

/// <summary>
/// Calls the Supabase PostgREST <c>public.place_ratings</c> endpoint with
/// explicit <c>[JsonPropertyName]</c> DTOs so Blazor WebAssembly IL trimming
/// never breaks deserialization. Reads include the authenticated-only
/// <c>profiles</c> embed only when an access token is available.
/// </summary>
public sealed class SupabaseRatingService : IRatingService
{
    private const int MinStars = 1;
    private const int MaxStars = 5;
    private const int MaxCommentLength = 500;

    private const string NotConfiguredMessage = "Ratings are unavailable because Supabase is not configured for this environment.";
    private const string AuthRequiredMessage = "Sign in to rate this place.";
    private const string ValidationMessage = "Choose 1 to 5 stars and keep your comment under 500 characters.";
    private const string DuplicateMessage = "You have already rated this place. Edit your existing rating instead.";
    private const string NotFoundMessage = "That rating could not be found. It may have been removed.";
    private const string NetworkFailureMessage = "Unable to reach the ratings service. Check your connection and try again.";
    private const string TimeoutFailureMessage = "The ratings request took too long. Please try again.";
    private const string ServerFailureMessage = "The ratings service returned an unexpected response. Please try again.";

    private readonly HttpClient _httpClient;
    private readonly SupabaseOptions _options;
    private readonly ISessionStorage _sessionStorage;
    private readonly ISupabaseAuthService _authService;

    public SupabaseRatingService(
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

    public async Task<RatingLoadResult> GetRatingsForPlaceAsync(
        string placeId,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return RatingLoadResult.Failure(RatingFailureReason.NotConfigured, NotConfiguredMessage);
        }

        try
        {
            AuthSession? session = await GetValidSessionAsync(cancellationToken);
            bool isAuthenticated = session is not null && !string.IsNullOrWhiteSpace(session.AccessToken);

            string escapedPlaceId = Uri.EscapeDataString(placeId ?? string.Empty);
            string select = isAuthenticated
                ? "id,place_id,user_id,stars,comment,created_at,updated_at,profiles(username,display_name)"
                : "id,place_id,user_id,stars,comment,created_at,updated_at";
            string path = $"/rest/v1/place_ratings?place_id=eq.{escapedPlaceId}&select={select}&order=updated_at.desc";

            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return RatingLoadResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
            ApplyHeaders(request, isAuthenticated ? session!.AccessToken : _options.AnonKey);

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? RatingLoadResult.Failure(RatingFailureReason.AuthRequired, AuthRequiredMessage)
                    : RatingLoadResult.Failure(
                        RatingFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            List<RatingRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<RatingRowDto>>(cancellationToken);

            if (rows is null)
            {
                return RatingLoadResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
            }

            List<PlaceRatingItem> ratings = new(rows.Count);

            foreach (RatingRowDto row in rows)
            {
                if (row is not null)
                {
                    ratings.Add(MapRow(row));
                }
            }

            return RatingLoadResult.Success(ratings);
        }
        catch (HttpRequestException)
        {
            return RatingLoadResult.Failure(RatingFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return RatingLoadResult.Failure(RatingFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return RatingLoadResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return RatingLoadResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<RatingMutationResult> CreateRatingAsync(
        string placeId,
        int stars,
        string? comment,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return RatingMutationResult.Failure(RatingFailureReason.NotConfigured, NotConfiguredMessage);
        }

        AuthSession? session = await TryGetValidSessionAsync(cancellationToken);
        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return RatingMutationResult.Failure(RatingFailureReason.AuthRequired, AuthRequiredMessage);
        }

        string? validationFailure = ValidateInput(stars, comment, out string normalizedComment);
        if (validationFailure is not null)
        {
            return RatingMutationResult.Failure(RatingFailureReason.ValidationFailed, validationFailure);
        }

        try
        {
            if (!TryCreateRequestUri("/rest/v1/place_ratings", out Uri? requestUri))
            {
                return RatingMutationResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
            ApplyHeaders(request, session.AccessToken);
            request.Headers.TryAddWithoutValidation("Prefer", "return=representation");
            request.Content = JsonContent.Create(new RatingInsertRequest
            {
                PlaceId = placeId ?? string.Empty,
                UserId = session.UserId ?? string.Empty,
                Stars = stars,
                Comment = normalizedComment
            });

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                return RatingMutationResult.Failure(RatingFailureReason.DuplicateRating, DuplicateMessage);
            }

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? RatingMutationResult.Failure(RatingFailureReason.AuthRequired, AuthRequiredMessage)
                    : RatingMutationResult.Failure(
                        RatingFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            List<RatingRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<RatingRowDto>>(cancellationToken);

            PlaceRatingItem? created = rows is { Count: > 0 } && rows[0] is not null
                ? MapRow(rows[0])
                : null;

            return RatingMutationResult.Success(created);
        }
        catch (HttpRequestException)
        {
            return RatingMutationResult.Failure(RatingFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return RatingMutationResult.Failure(RatingFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return RatingMutationResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return RatingMutationResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<RatingMutationResult> UpdateRatingAsync(
        string ratingId,
        int stars,
        string? comment,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return RatingMutationResult.Failure(RatingFailureReason.NotConfigured, NotConfiguredMessage);
        }

        AuthSession? session = await TryGetValidSessionAsync(cancellationToken);
        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return RatingMutationResult.Failure(RatingFailureReason.AuthRequired, AuthRequiredMessage);
        }

        string? validationFailure = ValidateInput(stars, comment, out string normalizedComment);
        if (validationFailure is not null)
        {
            return RatingMutationResult.Failure(RatingFailureReason.ValidationFailed, validationFailure);
        }

        try
        {
            string escapedRatingId = Uri.EscapeDataString(ratingId ?? string.Empty);
            string escapedUserId = Uri.EscapeDataString(session.UserId ?? string.Empty);
            string path = $"/rest/v1/place_ratings?id=eq.{escapedRatingId}&user_id=eq.{escapedUserId}";

            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return RatingMutationResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Patch, requestUri);
            ApplyHeaders(request, session.AccessToken);
            request.Headers.TryAddWithoutValidation("Prefer", "return=representation");
            request.Content = JsonContent.Create(new RatingUpdateRequest
            {
                Stars = stars,
                Comment = normalizedComment
            });

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? RatingMutationResult.Failure(RatingFailureReason.AuthRequired, AuthRequiredMessage)
                    : RatingMutationResult.Failure(
                        RatingFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            List<RatingRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<RatingRowDto>>(cancellationToken);

            if (rows is null || rows.Count == 0)
            {
                return RatingMutationResult.Failure(RatingFailureReason.NotFound, NotFoundMessage);
            }

            return RatingMutationResult.Success(rows[0] is not null ? MapRow(rows[0]) : null);
        }
        catch (HttpRequestException)
        {
            return RatingMutationResult.Failure(RatingFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return RatingMutationResult.Failure(RatingFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return RatingMutationResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return RatingMutationResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<RatingMutationResult> DeleteRatingAsync(
        string ratingId,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return RatingMutationResult.Failure(RatingFailureReason.NotConfigured, NotConfiguredMessage);
        }

        AuthSession? session = await TryGetValidSessionAsync(cancellationToken);
        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return RatingMutationResult.Failure(RatingFailureReason.AuthRequired, AuthRequiredMessage);
        }

        try
        {
            string escapedRatingId = Uri.EscapeDataString(ratingId ?? string.Empty);
            string escapedUserId = Uri.EscapeDataString(session.UserId ?? string.Empty);
            string path = $"/rest/v1/place_ratings?id=eq.{escapedRatingId}&user_id=eq.{escapedUserId}";

            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return RatingMutationResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Delete, requestUri);
            ApplyHeaders(request, session.AccessToken);

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? RatingMutationResult.Failure(RatingFailureReason.AuthRequired, AuthRequiredMessage)
                    : RatingMutationResult.Failure(
                        RatingFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            return RatingMutationResult.Success();
        }
        catch (HttpRequestException)
        {
            return RatingMutationResult.Failure(RatingFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return RatingMutationResult.Failure(RatingFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return RatingMutationResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return RatingMutationResult.Failure(RatingFailureReason.ServerError, ServerFailureMessage);
        }
    }

    private async Task<AuthSession?> GetValidSessionAsync(CancellationToken cancellationToken)
    {
        AuthSession? session = await _sessionStorage.GetSessionAsync(cancellationToken);

        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return null;
        }

        if (session.ExpiresAtUtc <= DateTimeOffset.UtcNow.AddSeconds(60))
        {
            if (string.IsNullOrWhiteSpace(session.RefreshToken))
            {
                return null;
            }

            AuthSession? refreshed = await _authService.RefreshSessionAsync(session.RefreshToken, cancellationToken);
            return refreshed is not null && !string.IsNullOrWhiteSpace(refreshed.AccessToken)
                ? refreshed
                : null;
        }

        return session;
    }

    private async Task<AuthSession?> TryGetValidSessionAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await GetValidSessionAsync(cancellationToken);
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

    private static string? ValidateInput(int stars, string? comment, out string normalizedComment)
    {
        normalizedComment = (comment ?? string.Empty).Trim();

        if (stars < MinStars || stars > MaxStars)
        {
            return ValidationMessage;
        }

        if (normalizedComment.Length > MaxCommentLength)
        {
            return ValidationMessage;
        }

        return null;
    }

    private bool TryCreateRequestUri(string path, out Uri? requestUri) =>
        Uri.TryCreate($"{_options.Url.TrimEnd('/')}{path}", UriKind.Absolute, out requestUri);

    private void ApplyHeaders(HttpRequestMessage request, string bearerToken)
    {
        request.Headers.TryAddWithoutValidation("apikey", _options.AnonKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        request.Headers.Accept.ParseAdd("application/json");
    }

    private static PlaceRatingItem MapRow(RatingRowDto row) => new(
        Id: row.Id?.Trim() ?? string.Empty,
        PlaceId: row.PlaceId?.Trim() ?? string.Empty,
        UserId: row.UserId?.Trim() ?? string.Empty,
        Stars: row.Stars ?? 0,
        Comment: row.Comment ?? string.Empty,
        CreatedAt: row.CreatedAt ?? default,
        UpdatedAt: row.UpdatedAt ?? default,
        ReviewerDisplayName: row.Profiles?.DisplayName ?? string.Empty,
        ReviewerUsername: row.Profiles?.Username ?? string.Empty);

    private sealed class RatingRowDto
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

        [JsonPropertyName("profiles")]
        public RatingProfileDto? Profiles { get; set; }
    }

    private sealed class RatingProfileDto
    {
        [JsonPropertyName("username")]
        public string? Username { get; set; }

        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }

    private sealed class RatingInsertRequest
    {
        [JsonPropertyName("place_id")]
        public string PlaceId { get; init; } = string.Empty;

        [JsonPropertyName("user_id")]
        public string UserId { get; init; } = string.Empty;

        [JsonPropertyName("stars")]
        public int Stars { get; init; }

        [JsonPropertyName("comment")]
        public string Comment { get; init; } = string.Empty;
    }

    private sealed class RatingUpdateRequest
    {
        [JsonPropertyName("stars")]
        public int Stars { get; init; }

        [JsonPropertyName("comment")]
        public string Comment { get; init; } = string.Empty;
    }
}
