using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IskolarsSaanTayo.Web.Services.Auth;

namespace IskolarsSaanTayo.Web.Services.Places;

/// <summary>
/// Calls the Supabase PostgREST <c>public.place_rankings_view</c> endpoint with
/// <see cref="HttpClient"/> and explicit <c>System.Net.Http.Json</c> DTOs so
/// Blazor WebAssembly IL trimming never breaks deserialization.
/// </summary>
public sealed class SupabasePlaceService : IPlaceService
{
    private const string RankingsViewPath = "/rest/v1/place_rankings_view?select=*&order=name.asc";

    private const string NotConfiguredMessage = "Places are unavailable because Supabase is not configured for this environment.";

    private const string NetworkFailureMessage = "Unable to reach the places service. Check your connection and try again.";

    private const string TimeoutFailureMessage = "Loading places took too long. Please try again.";

    private const string ServerFailureMessage = "The places service returned an unexpected response. Please try again.";

    private readonly HttpClient _httpClient;
    private readonly SupabaseOptions _options;

    public SupabasePlaceService(HttpClient httpClient, SupabaseOptions options)
    {
        _httpClient = httpClient;
        _options = options;
    }

    public bool IsConfigured => _options.IsConfigured;

    public async Task<PlaceLoadResult> GetPlacesAsync(CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return PlaceLoadResult.Failure(PlaceLoadFailureReason.NotConfigured, NotConfiguredMessage);
        }

        try
        {
            if (!Uri.TryCreate($"{_options.Url.TrimEnd('/')}{RankingsViewPath}", UriKind.Absolute, out Uri? requestUri))
            {
                return PlaceLoadResult.Failure(PlaceLoadFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
            request.Headers.TryAddWithoutValidation("apikey", _options.AnonKey);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.AnonKey);
            request.Headers.Accept.ParseAdd("application/json");

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return PlaceLoadResult.Failure(
                    PlaceLoadFailureReason.ServerError,
                    $"{ServerFailureMessage} (HTTP {(int)response.StatusCode})");
            }

            List<PlaceRankingsRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<PlaceRankingsRowDto>>(cancellationToken);

            if (rows is null)
            {
                return PlaceLoadResult.Failure(PlaceLoadFailureReason.ServerError, ServerFailureMessage);
            }

            return PlaceLoadResult.Success(MapRows(rows));
        }
        catch (HttpRequestException)
        {
            return PlaceLoadResult.Failure(PlaceLoadFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return PlaceLoadResult.Failure(PlaceLoadFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return PlaceLoadResult.Failure(PlaceLoadFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return PlaceLoadResult.Failure(PlaceLoadFailureReason.ServerError, ServerFailureMessage);
        }
    }

    private static List<PlaceSummary> MapRows(List<PlaceRankingsRowDto> rows)
    {
        List<PlaceSummary> places = new(rows.Count);

        foreach (PlaceRankingsRowDto row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Id))
            {
                continue;
            }

            places.Add(new PlaceSummary
            {
                PlaceId = row.Id.Trim(),
                Name = row.Name ?? string.Empty,
                Category = row.Category ?? string.Empty,
                Description = row.Description ?? string.Empty,
                PhotoUrl = row.PhotoUrl ?? string.Empty,
                Budget = row.Budget ?? string.Empty,
                VenueType = row.VenueType ?? string.Empty,
                HasWifi = row.HasWifi ?? false,
                HasCharging = row.HasCharging ?? false,
                AcceptsCash = row.AcceptsCash ?? false,
                AcceptsOnlinePayment = row.AcceptsOnlinePayment ?? false,
                Latitude = row.Latitude,
                Longitude = row.Longitude,
                Address = row.Address ?? string.Empty,
                AverageRating = SanitizeRating(row.AverageRating),
                ReviewCount = row.ReviewCount is int count && count > 0 ? count : 0
            });
        }

        return places;
    }

    private static double SanitizeRating(double? rating) =>
        rating is double value && double.IsFinite(value) && value >= 0.0
            ? Math.Round(value, 2)
            : 0.0;

    /// <summary>
    /// Row shape returned from <c>public.place_rankings_view</c> via PostgREST.
    /// Property names are explicit snake_case and value types are nullable so a
    /// single malformed row never fails the whole payload.
    /// </summary>
    private sealed class PlaceRankingsRowDto
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("category")]
        public string? Category { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("photo_url")]
        public string? PhotoUrl { get; set; }

        [JsonPropertyName("budget")]
        public string? Budget { get; set; }

        [JsonPropertyName("venue_type")]
        public string? VenueType { get; set; }

        [JsonPropertyName("has_wifi")]
        public bool? HasWifi { get; set; }

        [JsonPropertyName("has_charging")]
        public bool? HasCharging { get; set; }

        [JsonPropertyName("accepts_cash")]
        public bool? AcceptsCash { get; set; }

        [JsonPropertyName("accepts_online_payment")]
        public bool? AcceptsOnlinePayment { get; set; }

        [JsonPropertyName("latitude")]
        public double? Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double? Longitude { get; set; }

        [JsonPropertyName("address")]
        public string? Address { get; set; }

        [JsonPropertyName("average_rating")]
        public double? AverageRating { get; set; }

        [JsonPropertyName("review_count")]
        public int? ReviewCount { get; set; }
    }
}
