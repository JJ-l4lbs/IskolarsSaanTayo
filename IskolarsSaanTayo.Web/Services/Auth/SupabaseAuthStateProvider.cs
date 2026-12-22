using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace IskolarsSaanTayo.Web.Services.Auth;

/// <summary>
/// Builds the Blazor <see cref="AuthenticationState"/> from the persisted
/// Supabase session, refreshing expired tokens on startup and clearing
/// unrecoverable sessions.
/// </summary>
public sealed class SupabaseAuthStateProvider : AuthenticationStateProvider, IDisposable
{
    public const string AuthenticationType = "Supabase";
    public const string DisplayNameClaimType = "display_name";

    private const int RefreshWindowSeconds = 60;

    private readonly ISessionStorage _sessionStorage;
    private readonly ISupabaseAuthService _authService;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private bool _disposed;

    public SupabaseAuthStateProvider(
        ISessionStorage sessionStorage,
        ISupabaseAuthService authService)
    {
        _sessionStorage = sessionStorage;
        _authService = authService;
        _authService.SessionChanged += OnSessionChanged;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        AuthSession? session = await _sessionStorage.GetSessionAsync();

        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return CreateAnonymousState();
        }

        if (session.ExpiresAtUtc <= DateTimeOffset.UtcNow.AddSeconds(RefreshWindowSeconds))
        {
            await _refreshGate.WaitAsync();
            try
            {
                // Re-read inside the gate in case a concurrent refresh already replaced the session.
                session = await _sessionStorage.GetSessionAsync();

                if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
                {
                    return CreateAnonymousState();
                }

                if (session.ExpiresAtUtc <= DateTimeOffset.UtcNow.AddSeconds(RefreshWindowSeconds))
                {
                    if (string.IsNullOrWhiteSpace(session.RefreshToken))
                    {
                        await _sessionStorage.ClearSessionAsync();
                        return CreateAnonymousState();
                    }

                    AuthSession? refreshed = await _authService.RefreshSessionAsync(session.RefreshToken);
                    if (refreshed is null || string.IsNullOrWhiteSpace(refreshed.AccessToken))
                    {
                        await _sessionStorage.ClearSessionAsync();
                        return CreateAnonymousState();
                    }

                    session = refreshed;
                }
            }
            finally
            {
                _refreshGate.Release();
            }
        }

        return new AuthenticationState(CreatePrincipal(session));
    }

    public void NotifySessionUpdated() =>
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _authService.SessionChanged -= OnSessionChanged;
        _refreshGate.Dispose();
        _disposed = true;
    }

    private void OnSessionChanged()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private static AuthenticationState CreateAnonymousState() =>
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private static ClaimsPrincipal CreatePrincipal(AuthSession session)
    {
        string role = string.IsNullOrWhiteSpace(session.Role) ? "user" : session.Role;

        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, session.UserId ?? string.Empty),
            new(ClaimTypes.Name, session.Username ?? string.Empty),
            new(ClaimTypes.Email, session.Email ?? string.Empty),
            new(ClaimTypes.Role, role),
            new(DisplayNameClaimType, session.DisplayName ?? string.Empty)
        ];

        return new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationType));
    }
}
