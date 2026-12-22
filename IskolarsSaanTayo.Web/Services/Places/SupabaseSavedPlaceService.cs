using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IskolarsSaanTayo.Web.Services.Auth;

namespace IskolarsSaanTayo.Web.Services.Places;

/// <summary>
/// Calls the Supabase PostgREST <c>public.saved_places</c> endpoint with
/// explicit <c>[JsonPropertyName]</c> DTOs so Blazor WebAssembly IL trimming
/// never breaks deserialization.
/// </summary>
public sealed class SupabaseSavedPlaceService : ISavedPlaceService
{
    private const string NotConfiguredMessage = "Saved places are unavailable because Supabase is not configured for this environment.";
    private const string AuthRequiredMessage = "Sign in to bookmark places.";
    private const string NetworkFailureMessage = "Unable to reach the saved places service. Check your connection and try again.";
    private const string TimeoutFailureMessage = "The saved places request took too long. Please try again.";
    private const string ServerFailureMessage = "The saved places service returned an unexpected response. Please try again.";

    private readonly HttpClient _httpClient;
    private readonly SupabaseOptions _options;
    private readonly ISessionStorage _sessionStorage;
    private readonly ISupabaseAuthService _authService;

    public SupabaseSavedPlaceService(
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

    public async Task<SavedPlacesLoadResult> GetSavedPlaceIdsAsync(
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return SavedPlacesLoadResult.Failure(SavedPlaceFailureReason.NotConfigured, NotConfiguredMessage);
        }

        try
        {
            AuthSession? session = await GetValidSessionAsync(cancellationToken);
            if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
            {
                // Anonymous browsing works seamlessly without issuing a request.
                return SavedPlacesLoadResult.Success(new HashSet<string>(StringComparer.Ordinal));
            }

            string escapedUserId = Uri.EscapeDataString(session.UserId ?? string.Empty);
            string path = $"/rest/v1/saved_places?select=place_id&user_id=eq.{escapedUserId}";

            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return SavedPlacesLoadResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
            ApplyHeaders(request, session.AccessToken);

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? SavedPlacesLoadResult.Failure(SavedPlaceFailureReason.AuthRequired, AuthRequiredMessage)
                    : SavedPlacesLoadResult.Failure(
                        SavedPlaceFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            List<SavedPlaceRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<SavedPlaceRowDto>>(cancellationToken);

            if (rows is null)
            {
                return SavedPlacesLoadResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            HashSet<string> savedIds = new(StringComparer.Ordinal);
            foreach (SavedPlaceRowDto row in rows)
            {
                if (row is not null && !string.IsNullOrWhiteSpace(row.PlaceId))
                {
                    savedIds.Add(row.PlaceId.Trim());
                }
            }

            return SavedPlacesLoadResult.Success(savedIds);
        }
        catch (HttpRequestException)
        {
            return SavedPlacesLoadResult.Failure(SavedPlaceFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return SavedPlacesLoadResult.Failure(SavedPlaceFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return SavedPlacesLoadResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return SavedPlacesLoadResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<BookmarkMutationResult> SavePlaceAsync(
        string placeId,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.NotConfigured, NotConfiguredMessage);
        }

        AuthSession? session = await TryGetValidSessionAsync(cancellationToken);
        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.AuthRequired, AuthRequiredMessage);
        }

        try
        {
            if (!TryCreateRequestUri("/rest/v1/saved_places", out Uri? requestUri))
            {
                return BookmarkMutationResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
            ApplyHeaders(request, session.AccessToken);
            request.Headers.TryAddWithoutValidation("Prefer", "return=minimal,resolution=ignore-duplicates");
            request.Content = JsonContent.Create(new SavedPlaceInsertRequest
            {
                UserId = session.UserId ?? string.Empty,
                PlaceId = placeId ?? string.Empty
            });

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? BookmarkMutationResult.Failure(SavedPlaceFailureReason.AuthRequired, AuthRequiredMessage)
                    : BookmarkMutationResult.Failure(
                        SavedPlaceFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            return BookmarkMutationResult.Success();
        }
        catch (HttpRequestException)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<BookmarkMutationResult> UnsavePlaceAsync(
        string placeId,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.NotConfigured, NotConfiguredMessage);
        }

        AuthSession? session = await TryGetValidSessionAsync(cancellationToken);
        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.AuthRequired, AuthRequiredMessage);
        }

        try
        {
            string escapedUserId = Uri.EscapeDataString(session.UserId ?? string.Empty);
            string escapedPlaceId = Uri.EscapeDataString(placeId ?? string.Empty);
            string path = $"/rest/v1/saved_places?user_id=eq.{escapedUserId}&place_id=eq.{escapedPlaceId}";

            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return BookmarkMutationResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Delete, requestUri);
            ApplyHeaders(request, session.AccessToken);

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? BookmarkMutationResult.Failure(SavedPlaceFailureReason.AuthRequired, AuthRequiredMessage)
                    : BookmarkMutationResult.Failure(
                        SavedPlaceFailureReason.ServerError,
                        $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            return BookmarkMutationResult.Success();
        }
        catch (HttpRequestException)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return BookmarkMutationResult.Failure(SavedPlaceFailureReason.ServerError, ServerFailureMessage);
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

    private bool TryCreateRequestUri(string path, out Uri? requestUri) =>
        Uri.TryCreate($"{_options.Url.TrimEnd('/')}{path}", UriKind.Absolute, out requestUri);

    private void ApplyHeaders(HttpRequestMessage request, string bearerToken)
    {
        request.Headers.TryAddWithoutValidation("apikey", _options.AnonKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        request.Headers.Accept.ParseAdd("application/json");
    }

    private sealed class SavedPlaceRowDto
    {
        [JsonPropertyName("place_id")]
        public string? PlaceId { get; set; }
    }

    private sealed class SavedPlaceInsertRequest
    {
        [JsonPropertyName("user_id")]
        public string UserId { get; init; } = string.Empty;

        [JsonPropertyName("place_id")]
        public string PlaceId { get; init; } = string.Empty;
    }
}
