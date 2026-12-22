namespace IskolarsSaanTayo.Web.Services.Places;

/// <summary>
/// A single student review row loaded from <c>public.place_ratings</c>.
/// </summary>
public sealed record PlaceRatingItem(
    string Id = "",
    string PlaceId = "",
    string UserId = "",
    int Stars = 0,
    string Comment = "",
    DateTimeOffset CreatedAt = default,
    DateTimeOffset UpdatedAt = default,
    string ReviewerDisplayName = "",
    string ReviewerUsername = "")
{
    public string EffectiveReviewerName =>
        !string.IsNullOrWhiteSpace(ReviewerDisplayName)
            ? ReviewerDisplayName
            : (!string.IsNullOrWhiteSpace(ReviewerUsername)
                ? $"@{ReviewerUsername}"
                : "PUP Iskolar");
}

/// <summary>
/// Why a ratings operation failed. Mapped to distinct UI copy by the drawer.
/// </summary>
public enum RatingFailureReason
{
    None = 0,
    NotConfigured,
    AuthRequired,
    ValidationFailed,
    DuplicateRating,
    NotFound,
    NetworkError,
    Timeout,
    ServerError
}

/// <summary>
/// Outcome of <see cref="IRatingService.GetRatingsForPlaceAsync"/>.
/// </summary>
public sealed class RatingLoadResult
{
    private RatingLoadResult(
        bool isSuccess,
        RatingFailureReason failureReason,
        string errorMessage,
        IReadOnlyList<PlaceRatingItem> ratings)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
        Ratings = ratings;
    }

    public bool IsSuccess { get; }

    public RatingFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public IReadOnlyList<PlaceRatingItem> Ratings { get; }

    public static RatingLoadResult Success(IReadOnlyList<PlaceRatingItem> ratings) =>
        new(true, RatingFailureReason.None, string.Empty, ratings);

    public static RatingLoadResult Failure(RatingFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage, Array.Empty<PlaceRatingItem>());
}

/// <summary>
/// Outcome of a rating create, update, or delete operation.
/// </summary>
public sealed class RatingMutationResult
{
    private RatingMutationResult(
        bool isSuccess,
        RatingFailureReason failureReason,
        string errorMessage,
        PlaceRatingItem? rating)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
        Rating = rating;
    }

    public bool IsSuccess { get; }

    public RatingFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public PlaceRatingItem? Rating { get; }

    public static RatingMutationResult Success(PlaceRatingItem? rating = null) =>
        new(true, RatingFailureReason.None, string.Empty, rating);

    public static RatingMutationResult Failure(RatingFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage, null);
}
