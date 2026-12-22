using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IskolarsSaanTayo.Web.Services.Auth;
using IskolarsSaanTayo.Web.Services.Places;

namespace IskolarsSaanTayo.Web.Services.Admin;

/// <summary>
/// Calls Supabase PostgREST (<c>public.places</c>) and Storage (<c>place-images</c>)
/// using explicit <c>[JsonPropertyName]</c> snake_case DTOs so Blazor WebAssembly
/// IL trimming never breaks serialization.
/// </summary>
public sealed class SupabaseAdminPlaceService : IAdminPlaceService
{
    public const int MaxImageSizeBytes = 5_242_880;

    public static readonly IReadOnlyList<string> AllowedImageMimeTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];

    private const string PlacesEndpointPath = "/rest/v1/places";
    private const string StorageBucketName = "place-images";

    private const string NotConfiguredMessage = "Admin place management is unavailable because Supabase is not configured for this environment.";
    private const string AuthRequiredMessage = "Sign in as an administrator to continue.";
    private const string ForbiddenMessage = "Administrator access is required to perform this action.";
    private const string NotFoundMessage = "That place could not be found. It may have already been deleted.";
    private const string MissingPlaceIdMessage = "A valid place ID is required.";
    private const string EmptyFileMessage = "Select a non-empty image file to upload.";
    private const string FileTooLargeMessage = "Image must be 5 MB or smaller.";
    private const string UnsupportedFileTypeMessage = "Only JPEG, PNG, and WebP images are supported.";
    private const string NetworkFailureMessage = "Unable to reach the server. Check your connection and try again.";
    private const string TimeoutFailureMessage = "The request took too long. Please try again.";
    private const string ServerFailureMessage = "The server returned an unexpected response. Please try again.";

    private readonly HttpClient _httpClient;
    private readonly SupabaseOptions _options;
    private readonly ISessionStorage _sessionStorage;
    private readonly ISupabaseAuthService _authService;

    public SupabaseAdminPlaceService(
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

    public async Task<AdminPlaceMutationResult> CreatePlaceAsync(
        PlaceUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        (bool isValid, string validationError, PlaceUpsertRequest normalized) =
            PlaceUpsertValidator.Validate(request);

        if (!isValid)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ValidationFailed, validationError);
        }

        try
        {
            (AuthSession? session, AdminPlaceFailureReason failureReason, string failureMessage) =
                await GetValidAdminSessionAsync(cancellationToken);

            if (session is null)
            {
                return AdminPlaceMutationResult.Failure(failureReason, failureMessage);
            }

            if (!TryCreateRequestUri(PlacesEndpointPath, out Uri? requestUri))
            {
                return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage httpRequest = new(HttpMethod.Post, requestUri);
            ApplyAuthHeaders(httpRequest, session.AccessToken, includeRepresentationPrefer: true);
            httpRequest.Content = JsonContent.Create(ToPayloadDto(normalized, session.UserId));

            using HttpResponseMessage response = await _httpClient.SendAsync(httpRequest, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                (AdminPlaceFailureReason mappedReason, string mappedMessage) = MapHttpFailure(response.StatusCode);
                return AdminPlaceMutationResult.Failure(mappedReason, mappedMessage);
            }

            List<PlaceRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<PlaceRowDto>>(cancellationToken);

            if (rows is null || rows.Count == 0 || string.IsNullOrWhiteSpace(rows[0].Id))
            {
                return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            return AdminPlaceMutationResult.Success(MapRow(rows[0]));
        }
        catch (HttpRequestException)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<AdminPlaceMutationResult> UpdatePlaceAsync(
        string placeId,
        PlaceUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(placeId))
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ValidationFailed, MissingPlaceIdMessage);
        }

        (bool isValid, string validationError, PlaceUpsertRequest normalized) =
            PlaceUpsertValidator.Validate(request);

        if (!isValid)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ValidationFailed, validationError);
        }

        try
        {
            (AuthSession? session, AdminPlaceFailureReason failureReason, string failureMessage) =
                await GetValidAdminSessionAsync(cancellationToken);

            if (session is null)
            {
                return AdminPlaceMutationResult.Failure(failureReason, failureMessage);
            }

            string path = $"{PlacesEndpointPath}?id=eq.{Uri.EscapeDataString(placeId.Trim())}";
            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage httpRequest = new(HttpMethod.Patch, requestUri);
            ApplyAuthHeaders(httpRequest, session.AccessToken, includeRepresentationPrefer: true);
            httpRequest.Content = JsonContent.Create(ToPayloadDto(normalized, createdBy: null));

            using HttpResponseMessage response = await _httpClient.SendAsync(httpRequest, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                (AdminPlaceFailureReason mappedReason, string mappedMessage) = MapHttpFailure(response.StatusCode);
                return AdminPlaceMutationResult.Failure(mappedReason, mappedMessage);
            }

            List<PlaceRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<PlaceRowDto>>(cancellationToken);

            if (rows is null)
            {
                return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            if (rows.Count == 0)
            {
                return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.NotFound, NotFoundMessage);
            }

            if (string.IsNullOrWhiteSpace(rows[0].Id))
            {
                return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            return AdminPlaceMutationResult.Success(MapRow(rows[0]));
        }
        catch (HttpRequestException)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return AdminPlaceMutationResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<AdminPlaceDeleteResult> DeletePlaceAsync(
        string placeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(placeId))
        {
            return AdminPlaceDeleteResult.Failure(AdminPlaceFailureReason.ValidationFailed, MissingPlaceIdMessage);
        }

        try
        {
            (AuthSession? session, AdminPlaceFailureReason failureReason, string failureMessage) =
                await GetValidAdminSessionAsync(cancellationToken);

            if (session is null)
            {
                return AdminPlaceDeleteResult.Failure(failureReason, failureMessage);
            }

            string path = $"{PlacesEndpointPath}?id=eq.{Uri.EscapeDataString(placeId.Trim())}";
            if (!TryCreateRequestUri(path, out Uri? requestUri))
            {
                return AdminPlaceDeleteResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage httpRequest = new(HttpMethod.Delete, requestUri);
            ApplyAuthHeaders(httpRequest, session.AccessToken, includeRepresentationPrefer: true);

            using HttpResponseMessage response = await _httpClient.SendAsync(httpRequest, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                (AdminPlaceFailureReason mappedReason, string mappedMessage) = MapHttpFailure(response.StatusCode);
                return AdminPlaceDeleteResult.Failure(mappedReason, mappedMessage);
            }

            List<PlaceRowDto>? rows =
                await response.Content.ReadFromJsonAsync<List<PlaceRowDto>>(cancellationToken);

            if (rows is null)
            {
                return AdminPlaceDeleteResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            if (rows.Count == 0)
            {
                return AdminPlaceDeleteResult.Failure(AdminPlaceFailureReason.NotFound, NotFoundMessage);
            }

            return AdminPlaceDeleteResult.Success();
        }
        catch (HttpRequestException)
        {
            return AdminPlaceDeleteResult.Failure(AdminPlaceFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AdminPlaceDeleteResult.Failure(AdminPlaceFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return AdminPlaceDeleteResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return AdminPlaceDeleteResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
        }
    }

    public async Task<PlaceImageUploadResult> UploadPlaceImageAsync(
        byte[] content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            (AuthSession? session, AdminPlaceFailureReason failureReason, string failureMessage) =
                await GetValidAdminSessionAsync(cancellationToken);

            if (session is null)
            {
                return PlaceImageUploadResult.Failure(failureReason, failureMessage);
            }

            if (content is not { Length: > 0 })
            {
                return PlaceImageUploadResult.Failure(AdminPlaceFailureReason.ValidationFailed, EmptyFileMessage);
            }

            if (content.Length > MaxImageSizeBytes)
            {
                return PlaceImageUploadResult.Failure(AdminPlaceFailureReason.FileTooLarge, FileTooLargeMessage);
            }

            string normalizedContentType = (contentType ?? string.Empty).Trim().ToLowerInvariant();
            string? extension = GetImageExtension(normalizedContentType);
            if (extension is null)
            {
                return PlaceImageUploadResult.Failure(AdminPlaceFailureReason.UnsupportedFileType, UnsupportedFileTypeMessage);
            }

            string objectKey = $"places/{Guid.NewGuid():N}.{extension}";
            string uploadPath = $"/storage/v1/object/{StorageBucketName}/{objectKey}";

            if (!TryCreateRequestUri(uploadPath, out Uri? requestUri))
            {
                return PlaceImageUploadResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
            }

            using HttpRequestMessage httpRequest = new(HttpMethod.Post, requestUri);
            ApplyAuthHeaders(httpRequest, session.AccessToken, includeRepresentationPrefer: false);
            httpRequest.Headers.TryAddWithoutValidation("x-upsert", "true");

            ByteArrayContent byteContent = new(content);
            byteContent.Headers.ContentType = new MediaTypeHeaderValue(normalizedContentType);
            httpRequest.Content = byteContent;

            using HttpResponseMessage response = await _httpClient.SendAsync(httpRequest, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                (AdminPlaceFailureReason mappedReason, string mappedMessage) = MapHttpFailure(response.StatusCode);
                return PlaceImageUploadResult.Failure(mappedReason, mappedMessage);
            }

            string publicUrl = $"{_options.Url.TrimEnd('/')}/storage/v1/object/public/{StorageBucketName}/{objectKey}";
            return PlaceImageUploadResult.Success(publicUrl);
        }
        catch (HttpRequestException)
        {
            return PlaceImageUploadResult.Failure(AdminPlaceFailureReason.NetworkError, NetworkFailureMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return PlaceImageUploadResult.Failure(AdminPlaceFailureReason.Timeout, TimeoutFailureMessage);
        }
        catch (JsonException)
        {
            return PlaceImageUploadResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
        }
        catch (NotSupportedException)
        {
            return PlaceImageUploadResult.Failure(AdminPlaceFailureReason.ServerError, ServerFailureMessage);
        }
    }

    private async Task<(AuthSession? Session, AdminPlaceFailureReason FailureReason, string ErrorMessage)>
        GetValidAdminSessionAsync(CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            return (null, AdminPlaceFailureReason.NotConfigured, NotConfiguredMessage);
        }

        AuthSession? session = await _sessionStorage.GetSessionAsync(cancellationToken);

        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return (null, AdminPlaceFailureReason.AuthRequired, AuthRequiredMessage);
        }

        if (session.ExpiresAtUtc <= DateTimeOffset.UtcNow.AddSeconds(60))
        {
            if (string.IsNullOrWhiteSpace(session.RefreshToken))
            {
                return (null, AdminPlaceFailureReason.AuthRequired, AuthRequiredMessage);
            }

            AuthSession? refreshed = await _authService.RefreshSessionAsync(session.RefreshToken, cancellationToken);
            if (refreshed is null || string.IsNullOrWhiteSpace(refreshed.AccessToken))
            {
                return (null, AdminPlaceFailureReason.AuthRequired, AuthRequiredMessage);
            }

            session = refreshed;
        }

        if (string.IsNullOrWhiteSpace(session.UserId))
        {
            return (null, AdminPlaceFailureReason.AuthRequired, AuthRequiredMessage);
        }

        if (!string.Equals(session.Role, "admin", StringComparison.OrdinalIgnoreCase))
        {
            return (null, AdminPlaceFailureReason.Forbidden, ForbiddenMessage);
        }

        return (session, AdminPlaceFailureReason.None, string.Empty);
    }

    private bool TryCreateRequestUri(string path, out Uri? requestUri)
    {
        string baseUrl = _options.Url.TrimEnd('/');
        return Uri.TryCreate($"{baseUrl}{path}", UriKind.Absolute, out requestUri);
    }

    private void ApplyAuthHeaders(HttpRequestMessage request, string accessToken, bool includeRepresentationPrefer)
    {
        request.Headers.TryAddWithoutValidation("apikey", _options.AnonKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.ParseAdd("application/json");
        if (includeRepresentationPrefer)
        {
            request.Headers.TryAddWithoutValidation("Prefer", "return=representation");
        }
    }

    private static (AdminPlaceFailureReason Reason, string Message) MapHttpFailure(HttpStatusCode statusCode) =>
        statusCode switch
        {
            HttpStatusCode.Unauthorized => (AdminPlaceFailureReason.AuthRequired, AuthRequiredMessage),
            HttpStatusCode.Forbidden => (AdminPlaceFailureReason.Forbidden, ForbiddenMessage),
            HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => (
                AdminPlaceFailureReason.ValidationFailed,
                "Place details were rejected by the server. Check your inputs and try again."),
            HttpStatusCode.NotFound => (AdminPlaceFailureReason.NotFound, NotFoundMessage),
            HttpStatusCode.RequestEntityTooLarge => (AdminPlaceFailureReason.FileTooLarge, FileTooLargeMessage),
            _ => (AdminPlaceFailureReason.ServerError, $"{ServerFailureMessage} (HTTP {(int)statusCode})")
        };

    private static string? GetImageExtension(string normalizedContentType) =>
        normalizedContentType switch
        {
            "image/jpeg" => "jpg",
            "image/png" => "png",
            "image/webp" => "webp",
            _ => null
        };

    private static PlaceMutationPayloadDto ToPayloadDto(PlaceUpsertRequest request, string? createdBy) =>
        new()
        {
            Name = request.Name,
            Category = request.Category,
            Description = request.Description,
            PhotoUrl = request.PhotoUrl,
            Budget = request.Budget,
            VenueType = request.VenueType,
            HasWifi = request.HasWifi,
            HasCharging = request.HasCharging,
            AcceptsCash = request.AcceptsCash,
            AcceptsOnlinePayment = request.AcceptsOnlinePayment,
            Latitude = request.Latitude!.Value,
            Longitude = request.Longitude!.Value,
            Address = request.Address,
            CreatedBy = createdBy
        };

    private static PlaceSummary MapRow(PlaceRowDto row) =>
        new()
        {
            PlaceId = row.Id?.Trim() ?? string.Empty,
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
            AverageRating = 0.0,
            ReviewCount = 0
        };

    private sealed class PlaceMutationPayloadDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("photo_url")]
        public string PhotoUrl { get; set; } = string.Empty;

        [JsonPropertyName("budget")]
        public string Budget { get; set; } = string.Empty;

        [JsonPropertyName("venue_type")]
        public string VenueType { get; set; } = string.Empty;

        [JsonPropertyName("has_wifi")]
        public bool HasWifi { get; set; }

        [JsonPropertyName("has_charging")]
        public bool HasCharging { get; set; }

        [JsonPropertyName("accepts_cash")]
        public bool AcceptsCash { get; set; }

        [JsonPropertyName("accepts_online_payment")]
        public bool AcceptsOnlinePayment { get; set; }

        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }

        [JsonPropertyName("address")]
        public string Address { get; set; } = string.Empty;

        [JsonPropertyName("created_by")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? CreatedBy { get; set; }
    }

    private sealed class PlaceRowDto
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
    }
}
