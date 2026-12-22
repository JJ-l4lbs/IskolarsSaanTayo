namespace IskolarsSaanTayo.Web.Services.Auth;

/// <summary>
/// Trimming-safe client for Supabase GoTrue authentication and the
/// <c>resolve_username_email</c>, <c>verify_admin_code</c>, and
/// <c>promote_to_admin</c> PostgREST RPCs.
/// </summary>
public interface ISupabaseAuthService
{
    bool IsConfigured { get; }

    /// <summary>
    /// Raised after a session is persisted or cleared so the authentication
    /// state provider can refresh its claims principal.
    /// </summary>
    event Action? SessionChanged;

    Task<WebAuthResult> SignInAsync(
        string identifier,
        string password,
        CancellationToken cancellationToken = default);

    Task<WebAuthResult> SignUpAsync(
        string username,
        string email,
        string password,
        string confirmPassword,
        CancellationToken cancellationToken = default);

    Task<WebAuthResult> SignInAdminAsync(
        string identifier,
        string password,
        string adminCode,
        CancellationToken cancellationToken = default);

    Task<AuthSession?> RefreshSessionAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    Task SignOutAsync(CancellationToken cancellationToken = default);
}
