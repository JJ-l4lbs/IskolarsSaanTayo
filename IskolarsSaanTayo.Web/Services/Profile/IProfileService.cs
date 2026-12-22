namespace IskolarsSaanTayo.Web.Services.Profile;

/// <summary>
/// Reads and updates the signed-in user's profile and authored reviews.
/// </summary>
public interface IProfileService
{
    bool IsConfigured { get; }

    Task<ProfileLoadResult> GetCurrentProfileAsync(CancellationToken cancellationToken = default);

    Task<ProfileUpdateResult> UpdateProfileAsync(
        string? displayName,
        string? bio,
        CancellationToken cancellationToken = default);

    Task<UserReviewsLoadResult> GetMyReviewsAsync(CancellationToken cancellationToken = default);
}
