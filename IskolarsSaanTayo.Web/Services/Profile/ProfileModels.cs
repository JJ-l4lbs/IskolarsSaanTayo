namespace IskolarsSaanTayo.Web.Services.Profile;

/// <summary>
/// Authenticated user's profile row from <c>public.profiles</c>, hydrated with
/// the session email for display.
/// </summary>
public sealed record UserProfileItem(
    string Id = "",
    string Username = "",
    string Email = "",
    string DisplayName = "",
    string Bio = "",
    string Role = "user")
{
    public string EffectiveDisplayName =>
        !string.IsNullOrWhiteSpace(DisplayName)
            ? DisplayName
            : (!string.IsNullOrWhiteSpace(Username) ? Username : "PUP Iskolar");

    public string AvatarInitial
    {
        get
        {
            string trimmed = EffectiveDisplayName.Trim();
            return trimmed.Length > 0
                ? char.ToUpperInvariant(trimmed[0]).ToString()
                : "I";
        }
    }
}

/// <summary>
/// Review authored by the signed-in user, with embedded place metadata.
/// </summary>
public sealed record UserReviewItem(
    string Id = "",
    string PlaceId = "",
    string PlaceName = "",
    string PlaceCategory = "",
    int Stars = 0,
    string Comment = "",
    DateTimeOffset CreatedAt = default,
    DateTimeOffset UpdatedAt = default)
{
    public string EffectivePlaceName =>
        !string.IsNullOrWhiteSpace(PlaceName) ? PlaceName : "Unnamed Place";
}

/// <summary>
/// Why a profile or user-reviews operation failed.
/// </summary>
public enum ProfileFailureReason
{
    None = 0,
    NotConfigured,
    AuthRequired,
    ValidationFailed,
    NotFound,
    NetworkError,
    Timeout,
    ServerError
}

/// <summary>
/// Outcome of <see cref="IProfileService.GetCurrentProfileAsync"/>.
/// </summary>
public sealed class ProfileLoadResult
{
    private ProfileLoadResult(
        bool isSuccess,
        ProfileFailureReason failureReason,
        string errorMessage,
        UserProfileItem? profile)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
        Profile = profile;
    }

    public bool IsSuccess { get; }

    public ProfileFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public UserProfileItem? Profile { get; }

    public static ProfileLoadResult Success(UserProfileItem profile) =>
        new(true, ProfileFailureReason.None, string.Empty, profile);

    public static ProfileLoadResult Failure(ProfileFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage, null);
}

/// <summary>
/// Outcome of <see cref="IProfileService.UpdateProfileAsync"/>.
/// </summary>
public sealed class ProfileUpdateResult
{
    private ProfileUpdateResult(
        bool isSuccess,
        ProfileFailureReason failureReason,
        string errorMessage,
        UserProfileItem? profile)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
        Profile = profile;
    }

    public bool IsSuccess { get; }

    public ProfileFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public UserProfileItem? Profile { get; }

    public static ProfileUpdateResult Success(UserProfileItem profile) =>
        new(true, ProfileFailureReason.None, string.Empty, profile);

    public static ProfileUpdateResult Failure(ProfileFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage, null);
}

/// <summary>
/// Outcome of <see cref="IProfileService.GetMyReviewsAsync"/>.
/// </summary>
public sealed class UserReviewsLoadResult
{
    private UserReviewsLoadResult(
        bool isSuccess,
        ProfileFailureReason failureReason,
        string errorMessage,
        IReadOnlyList<UserReviewItem> reviews)
    {
        IsSuccess = isSuccess;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
        Reviews = reviews;
    }

    public bool IsSuccess { get; }

    public ProfileFailureReason FailureReason { get; }

    public string ErrorMessage { get; }

    public IReadOnlyList<UserReviewItem> Reviews { get; }

    public static UserReviewsLoadResult Success(IReadOnlyList<UserReviewItem> reviews) =>
        new(true, ProfileFailureReason.None, string.Empty, reviews);

    public static UserReviewsLoadResult Failure(ProfileFailureReason reason, string errorMessage) =>
        new(false, reason, errorMessage, Array.Empty<UserReviewItem>());
}
