using System;
using IskolarsSaanTayo.Constants;
using IskolarsSaanTayo.Validation;
using IskolarsSaanTayo.Web.Services.Places;

namespace IskolarsSaanTayo.Web.Services.Admin;

/// <summary>
/// Input payload for creating or updating a place via <see cref="IAdminPlaceService"/>.
/// </summary>
public sealed record PlaceUpsertRequest
{
    public string Name { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string PhotoUrl { get; init; } = string.Empty;

    public string Budget { get; init; } = string.Empty;

    public string VenueType { get; init; } = string.Empty;

    public bool HasWifi { get; init; }

    public bool HasCharging { get; init; }

    public bool AcceptsCash { get; init; }

    public bool AcceptsOnlinePayment { get; init; }

    public double? Latitude { get; init; }

    public double? Longitude { get; init; }

    public string Address { get; init; } = string.Empty;
}

/// <summary>
/// Failure reasons for admin place CRUD and image upload operations.
/// </summary>
public enum AdminPlaceFailureReason
{
    None = 0,
    NotConfigured,
    AuthRequired,
    Forbidden,
    ValidationFailed,
    NotFound,
    FileTooLarge,
    UnsupportedFileType,
    NetworkError,
    Timeout,
    ServerError
}

/// <summary>
/// Outcome of creating or updating a place.
/// </summary>
public sealed class AdminPlaceMutationResult
{
    private AdminPlaceMutationResult(
        bool isSuccess,
        AdminPlaceFailureReason failureReason,
        string errorMessage,
        PlaceSummary? place)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
        Place = place;
    }

    public bool IsSuccess { get; }

    public AdminPlaceFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public PlaceSummary? Place { get; }

    public static AdminPlaceMutationResult Success(PlaceSummary place) =>
        new(true, AdminPlaceFailureReason.None, string.Empty, place);

    public static AdminPlaceMutationResult Failure(AdminPlaceFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage, null);
}

/// <summary>
/// Outcome of deleting a place.
/// </summary>
public sealed class AdminPlaceDeleteResult
{
    private AdminPlaceDeleteResult(
        bool isSuccess,
        AdminPlaceFailureReason failureReason,
        string errorMessage)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
    }

    public bool IsSuccess { get; }

    public AdminPlaceFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public static AdminPlaceDeleteResult Success() =>
        new(true, AdminPlaceFailureReason.None, string.Empty);

    public static AdminPlaceDeleteResult Failure(AdminPlaceFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage);
}

/// <summary>
/// Outcome of uploading a place image to Supabase Storage.
/// </summary>
public sealed class PlaceImageUploadResult
{
    private PlaceImageUploadResult(
        bool isSuccess,
        AdminPlaceFailureReason failureReason,
        string errorMessage,
        string publicUrl)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
        PublicUrl = publicUrl;
    }

    public bool IsSuccess { get; }

    public AdminPlaceFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public string PublicUrl { get; }

    public static PlaceImageUploadResult Success(string publicUrl) =>
        new(true, AdminPlaceFailureReason.None, string.Empty, publicUrl);

    public static PlaceImageUploadResult Failure(AdminPlaceFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage, string.Empty);
}

/// <summary>
/// Validates and normalizes <see cref="PlaceUpsertRequest"/> values against
/// shared domain constants and the 1 km PUP Main Campus radius rule.
/// </summary>
public static class PlaceUpsertValidator
{
    public const int MaxNameLength = 120;
    public const int MaxDescriptionLength = 1000;
    public const int MaxAddressLength = 250;
    public const int MaxPhotoUrlLength = 500;

    public static (bool IsValid, string ErrorMessage, PlaceUpsertRequest Normalized) Validate(PlaceUpsertRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        string name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return (false, "Place name is required.", request);
        }

        if (name.Length > MaxNameLength)
        {
            return (false, $"Place name must be {MaxNameLength} characters or fewer.", request);
        }

        string? canonicalCategory = FindMatch(PlaceConstants.Categories, request.Category);
        if (canonicalCategory is null)
        {
            return (false, "Select a valid category.", request);
        }

        string description = (request.Description ?? string.Empty).Trim();
        if (description.Length > MaxDescriptionLength)
        {
            return (false, $"Description must be {MaxDescriptionLength} characters or fewer.", request);
        }

        string? canonicalBudget = FindMatch(PlaceConstants.Budgets, request.Budget);
        if (canonicalBudget is null)
        {
            return (false, "Select a valid budget tier.", request);
        }

        string? canonicalVenueType = FindMatch(PlaceConstants.VenueTypes, request.VenueType);
        if (canonicalVenueType is null)
        {
            return (false, "Select a valid venue type.", request);
        }

        string address = (request.Address ?? string.Empty).Trim();
        if (address.Length > MaxAddressLength)
        {
            return (false, $"Address must be {MaxAddressLength} characters or fewer.", request);
        }

        string photoUrl = (request.PhotoUrl ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(photoUrl))
        {
            if (photoUrl.Length > MaxPhotoUrlLength)
            {
                return (false, $"Photo URL must be {MaxPhotoUrlLength} characters or fewer.", request);
            }

            if (ContainsWhitespace(photoUrl))
            {
                return (false, "Photo URL cannot contain spaces or whitespace.", request);
            }

            if (!IsValidPhotoUrl(photoUrl))
            {
                return (false, "Photo URL must be a valid http/https URL or relative path.", request);
            }
        }

        if (!request.Latitude.HasValue || !request.Longitude.HasValue)
        {
            return (false, "Latitude and longitude are required.", request);
        }

        double latitude = request.Latitude.Value;
        double longitude = request.Longitude.Value;

        if (!CoordinateValidator.IsValidCoordinate(latitude, longitude))
        {
            return (false, "Enter valid geographic coordinates (latitude -90 to 90, longitude -180 to 180).", request);
        }

        if (!CoordinateValidator.IsWithinPupRadius(latitude, longitude, PlaceConstants.MaxCampusRadiusMeters))
        {
            double distance = CoordinateValidator.CalculateDistanceMeters(
                PlaceConstants.PupMainCampusLatitude,
                PlaceConstants.PupMainCampusLongitude,
                latitude,
                longitude);
            return (
                false,
                $"Coordinates must be within {PlaceConstants.MaxCampusRadiusMeters:0} m of PUP Main Campus (currently {distance:0} m away).",
                request);
        }

        PlaceUpsertRequest normalized = request with
        {
            Name = name,
            Category = canonicalCategory,
            Description = description,
            PhotoUrl = photoUrl,
            Budget = canonicalBudget,
            VenueType = canonicalVenueType,
            Address = address,
            Latitude = latitude,
            Longitude = longitude
        };

        return (true, string.Empty, normalized);
    }

    private static string? FindMatch(IReadOnlyList<string> allowedValues, string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        string trimmed = candidate.Trim();
        foreach (string allowed in allowedValues)
        {
            if (string.Equals(allowed, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return allowed;
            }
        }

        return null;
    }

    private static bool ContainsWhitespace(string value)
    {
        foreach (char ch in value)
        {
            if (char.IsWhiteSpace(ch))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsValidPhotoUrl(string value)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out Uri? absoluteUri))
        {
            return string.Equals(absoluteUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(absoluteUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        }

        return Uri.TryCreate(value, UriKind.Relative, out _);
    }
}
