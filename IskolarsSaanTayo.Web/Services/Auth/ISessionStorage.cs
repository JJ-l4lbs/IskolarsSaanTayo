namespace IskolarsSaanTayo.Web.Services.Auth;

/// <summary>
/// Persists the active Supabase session so a browser refresh keeps the user
/// signed in. Implemented over <c>localStorage</c> in the browser and over an
/// in-memory store in tests.
/// </summary>
public interface ISessionStorage
{
    Task<AuthSession?> GetSessionAsync(CancellationToken cancellationToken = default);

    Task SetSessionAsync(AuthSession session, CancellationToken cancellationToken = default);

    Task ClearSessionAsync(CancellationToken cancellationToken = default);
}
