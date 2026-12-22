namespace IskolarsSaanTayo.Web.Services.Places;

/// <summary>
/// Trimming-safe client for bookmarks stored in <c>public.saved_places</c>.
/// </summary>
public interface ISavedPlaceService
{
    bool IsConfigured { get; }

    Task<SavedPlacesLoadResult> GetSavedPlaceIdsAsync(CancellationToken cancellationToken = default);

    Task<BookmarkMutationResult> SavePlaceAsync(string placeId, CancellationToken cancellationToken = default);

    Task<BookmarkMutationResult> UnsavePlaceAsync(string placeId, CancellationToken cancellationToken = default);
}
