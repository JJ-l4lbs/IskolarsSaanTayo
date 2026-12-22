namespace IskolarsSaanTayo.Web.Services.Places;

/// <summary>
/// Why a saved-places operation failed. Mapped to distinct UI copy by Browse.
/// </summary>
public enum SavedPlaceFailureReason
{
    None = 0,
    NotConfigured,
    AuthRequired,
    NetworkError,
    Timeout,
    ServerError
}

/// <summary>
/// Outcome of <see cref="ISavedPlaceService.GetSavedPlaceIdsAsync"/>.
/// </summary>
public sealed class SavedPlacesLoadResult
{
    private SavedPlacesLoadResult(
        bool isSuccess,
        SavedPlaceFailureReason failureReason,
        string errorMessage,
        IReadOnlySet<string> savedPlaceIds)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
        SavedPlaceIds = savedPlaceIds;
    }

    public bool IsSuccess { get; }

    public SavedPlaceFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public IReadOnlySet<string> SavedPlaceIds { get; }

    public static SavedPlacesLoadResult Success(IReadOnlySet<string> savedPlaceIds) =>
        new(true, SavedPlaceFailureReason.None, string.Empty, savedPlaceIds);

    public static SavedPlacesLoadResult Failure(SavedPlaceFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage, new HashSet<string>(StringComparer.Ordinal));
}

/// <summary>
/// Outcome of bookmarking or removing a bookmark.
/// </summary>
public sealed class BookmarkMutationResult
{
    private BookmarkMutationResult(
        bool isSuccess,
        SavedPlaceFailureReason failureReason,
        string errorMessage)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
    }

    public bool IsSuccess { get; }

    public SavedPlaceFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public static BookmarkMutationResult Success() =>
        new(true, SavedPlaceFailureReason.None, string.Empty);

    public static BookmarkMutationResult Failure(SavedPlaceFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage);
}
