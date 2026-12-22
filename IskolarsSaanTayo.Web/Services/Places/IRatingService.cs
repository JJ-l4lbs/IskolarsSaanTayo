namespace IskolarsSaanTayo.Web.Services.Places;

/// <summary>
/// Trimming-safe client for 1–5 star ratings stored in <c>public.place_ratings</c>.
/// </summary>
public interface IRatingService
{
    bool IsConfigured { get; }

    Task<RatingLoadResult> GetRatingsForPlaceAsync(string placeId, CancellationToken cancellationToken = default);

    Task<RatingMutationResult> CreateRatingAsync(
        string placeId,
        int stars,
        string? comment,
        CancellationToken cancellationToken = default);

    Task<RatingMutationResult> UpdateRatingAsync(
        string ratingId,
        int stars,
        string? comment,
        CancellationToken cancellationToken = default);

    Task<RatingMutationResult> DeleteRatingAsync(string ratingId, CancellationToken cancellationToken = default);
}
