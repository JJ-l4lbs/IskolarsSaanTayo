using System.Text.Json;
using Microsoft.JSInterop;

namespace IskolarsSaanTayo.Web.Services.Auth;

/// <summary>
/// Stores the Supabase session as JSON in browser <c>localStorage</c> under
/// <see cref="StorageKey"/>. Corrupt or unreadable payloads are discarded and
/// treated as a signed-out session instead of crashing the app.
/// </summary>
public sealed class BrowserSessionStorage : ISessionStorage
{
    public const string StorageKey = "iskolars.supabase.session";

    private readonly IJSRuntime _jsRuntime;

    public BrowserSessionStorage(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task<AuthSession?> GetSessionAsync(CancellationToken cancellationToken = default)
    {
        string? payload = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", cancellationToken, StorageKey);

        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        try
        {
            AuthSession? session = JsonSerializer.Deserialize<AuthSession>(payload);

            if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
            {
                await ClearSessionAsync(cancellationToken);
                return null;
            }

            return session;
        }
        catch (JsonException)
        {
            await ClearSessionAsync(cancellationToken);
            return null;
        }
    }

    public async Task SetSessionAsync(AuthSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        string payload = JsonSerializer.Serialize(session);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", cancellationToken, StorageKey, payload);
    }

    public async Task ClearSessionAsync(CancellationToken cancellationToken = default)
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", cancellationToken, StorageKey);
    }
}
