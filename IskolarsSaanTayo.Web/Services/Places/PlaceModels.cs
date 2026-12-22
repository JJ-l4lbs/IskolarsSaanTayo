using IskolarsSaanTayo.Constants;
using IskolarsSaanTayo.Validation;

namespace IskolarsSaanTayo.Web.Services.Places;

/// <summary>
/// A place with its aggregated rating summary, as exposed by
/// <c>public.place_rankings_view</c>. Values arriving from storage are treated
/// as untrusted, so use <see cref="HasValidCoordinates"/> before mapping.
/// </summary>
public sealed record PlaceSummary
{
    public string PlaceId { get; init; } = string.Empty;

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

    public double AverageRating { get; init; }

    public int ReviewCount { get; init; }

    public bool HasValidCoordinates =>
        Latitude.HasValue
        && Longitude.HasValue
        && CoordinateValidator.IsValidCoordinate(Latitude.Value, Longitude.Value);
}

/// <summary>
/// Why a place load failed. Mapped to distinct UI copy by the map view.
/// </summary>
public enum PlaceLoadFailureReason
{
    None = 0,
    NotConfigured,
    NetworkError,
    Timeout,
    ServerError
}

/// <summary>
/// Outcome of <see cref="IPlaceService.GetPlacesAsync"/>.
/// </summary>
public sealed class PlaceLoadResult
{
    private PlaceLoadResult(
        bool isSuccess,
        PlaceLoadFailureReason failureReason,
        string errorMessage,
        IReadOnlyList<PlaceSummary> places)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
        Places = places;
    }

    public bool IsSuccess { get; }

    public PlaceLoadFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public IReadOnlyList<PlaceSummary> Places { get; }

    public static PlaceLoadResult Success(IReadOnlyList<PlaceSummary> places) =>
        new(true, PlaceLoadFailureReason.None, string.Empty, places);

    public static PlaceLoadResult Failure(PlaceLoadFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage, Array.Empty<PlaceSummary>());
}

/// <summary>
/// Sort order options for the Browse Places grid.
/// </summary>
public enum PlaceSortOption
{
    NameAsc = 0,
    HighestRated,
    MostReviewed,
    NearestToPup
}

/// <summary>
/// Full filter and sort criteria used by the Browse Places page.
/// </summary>
public sealed record PlaceFilterCriteria
{
    public string? SearchQuery { get; init; }

    public string? Category { get; init; }

    public string? Budget { get; init; }

    public string? VenueType { get; init; }

    public bool RequireWifi { get; init; }

    public bool RequireCharging { get; init; }

    public bool RequireCash { get; init; }

    public bool RequireOnlinePayment { get; init; }

    public bool SavedOnly { get; init; }

    public IReadOnlySet<string>? SavedPlaceIds { get; init; }

    public PlaceSortOption SortBy { get; init; } = PlaceSortOption.NameAsc;
}

/// <summary>
/// Pure search and category filtering shared by the desktop rail and mobile sheet.
/// </summary>
public static class PlaceFilterHelper
{
    public const string AllCategories = "All";

    public static bool IsCategoryFilterActive(string? selectedCategory) =>
        !string.IsNullOrWhiteSpace(selectedCategory)
        && !string.Equals(selectedCategory.Trim(), AllCategories, StringComparison.OrdinalIgnoreCase);

    private static bool IsFilterValueActive(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && !string.Equals(value.Trim(), AllCategories, StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<PlaceSummary> Filter(
        IReadOnlyList<PlaceSummary> places,
        string? searchQuery,
        string? selectedCategory)
    {
        ArgumentNullException.ThrowIfNull(places);

        string query = searchQuery?.Trim() ?? string.Empty;
        bool hasQuery = query.Length > 0;
        bool hasCategory = IsCategoryFilterActive(selectedCategory);

        if (!hasQuery && !hasCategory)
        {
            return places;
        }

        List<PlaceSummary> matches = new();

        foreach (PlaceSummary place in places)
        {
            if (hasCategory
                && !string.Equals(place.Category, selectedCategory!.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (hasQuery && !MatchesQuery(place, query))
            {
                continue;
            }

            matches.Add(place);
        }

        return matches;
    }

    public static IReadOnlyList<PlaceSummary> FilterAndSort(
        IReadOnlyList<PlaceSummary> places,
        PlaceFilterCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(criteria);

        IReadOnlyList<PlaceSummary> initialMatches =
            Filter(places, criteria.SearchQuery, criteria.Category);

        bool hasBudget = IsFilterValueActive(criteria.Budget);
        bool hasVenueType = IsFilterValueActive(criteria.VenueType);
        string? budget = hasBudget ? criteria.Budget!.Trim() : null;
        string? venueType = hasVenueType ? criteria.VenueType!.Trim() : null;

        List<PlaceSummary> matches = new(initialMatches.Count);

        foreach (PlaceSummary place in initialMatches)
        {
            if (hasBudget
                && !string.Equals(place.Budget, budget, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (hasVenueType
                && !string.Equals(place.VenueType, venueType, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (criteria.RequireWifi && !place.HasWifi)
            {
                continue;
            }

            if (criteria.RequireCharging && !place.HasCharging)
            {
                continue;
            }

            if (criteria.RequireCash && !place.AcceptsCash)
            {
                continue;
            }

            if (criteria.RequireOnlinePayment && !place.AcceptsOnlinePayment)
            {
                continue;
            }

            if (criteria.SavedOnly && criteria.SavedPlaceIds?.Contains(place.PlaceId) != true)
            {
                continue;
            }

            matches.Add(place);
        }

        IEnumerable<PlaceSummary> sorted = criteria.SortBy switch
        {
            PlaceSortOption.HighestRated => matches
                .OrderByDescending(place => place.AverageRating)
                .ThenByDescending(place => place.ReviewCount)
                .ThenBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(place => place.PlaceId, StringComparer.OrdinalIgnoreCase),
            PlaceSortOption.MostReviewed => matches
                .OrderByDescending(place => place.ReviewCount)
                .ThenByDescending(place => place.AverageRating)
                .ThenBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(place => place.PlaceId, StringComparer.OrdinalIgnoreCase),
            PlaceSortOption.NearestToPup => matches
                .OrderBy(place => place.HasValidCoordinates ? 0 : 1)
                .ThenBy(place => place.HasValidCoordinates
                    ? CoordinateValidator.CalculateDistanceMeters(
                        PlaceConstants.PupMainCampusLatitude,
                        PlaceConstants.PupMainCampusLongitude,
                        place.Latitude!.Value,
                        place.Longitude!.Value)
                    : double.MaxValue)
                .ThenBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(place => place.PlaceId, StringComparer.OrdinalIgnoreCase),
            _ => matches
                .OrderBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(place => place.PlaceId, StringComparer.OrdinalIgnoreCase)
        };

        return sorted.ToList();
    }

    private static bool MatchesQuery(PlaceSummary place, string query) =>
        Contains(place.Name, query)
        || Contains(place.Address, query)
        || Contains(place.Description, query)
        || Contains(place.Category, query)
        || Contains(place.Budget, query)
        || Contains(place.VenueType, query);

    private static bool Contains(string? source, string query) =>
        !string.IsNullOrEmpty(source)
        && source.Contains(query, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Aggregate statistics computed for the currently ranked places.
/// </summary>
public sealed record RankingsStats(int TotalRanked, int TotalReviews, double AverageRating);

/// <summary>
/// Ordered rankings list and summary statistics produced by <see cref="PlaceRankingsHelper"/>.
/// </summary>
public sealed record PlaceRankingsResult(IReadOnlyList<PlaceSummary> RankedPlaces, RankingsStats Stats);

/// <summary>
/// Pure ranking and summary calculation for the Rankings page.
/// </summary>
public static class PlaceRankingsHelper
{
    public static PlaceRankingsResult Build(IReadOnlyList<PlaceSummary> places, string? category = null)
    {
        ArgumentNullException.ThrowIfNull(places);

        bool hasCategory = PlaceFilterHelper.IsCategoryFilterActive(category);
        string? normalizedCategory = hasCategory ? category!.Trim() : null;

        List<PlaceSummary> ranked = places
            .Where(place => place.ReviewCount > 0)
            .Where(place => !hasCategory || string.Equals(place.Category, normalizedCategory, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(place => place.AverageRating)
            .ThenByDescending(place => place.ReviewCount)
            .ThenBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(place => place.PlaceId, StringComparer.OrdinalIgnoreCase)
            .ToList();

        int totalRanked = ranked.Count;
        int totalReviews = ranked.Sum(place => place.ReviewCount);
        double averageRating = totalRanked > 0
            ? Math.Round(ranked.Average(place => place.AverageRating), 2)
            : 0.0;

        return new PlaceRankingsResult(
            ranked,
            new RankingsStats(totalRanked, totalReviews, averageRating));
    }
}
