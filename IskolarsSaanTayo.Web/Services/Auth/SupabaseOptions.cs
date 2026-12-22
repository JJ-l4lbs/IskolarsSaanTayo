namespace IskolarsSaanTayo.Web.Services.Auth;

/// <summary>
/// Strongly typed Supabase project settings bound from the <c>Supabase</c>
/// section of <c>wwwroot/appsettings.json</c>. Empty values are allowed; auth
/// calls fail gracefully with <see cref="WebAuthFailureReason.NotConfigured"/>
/// until both <see cref="Url"/> and <see cref="AnonKey"/> are supplied.
/// </summary>
public sealed class SupabaseOptions
{
    public string Url { get; set; } = string.Empty;

    public string AnonKey { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Url)
        && !string.IsNullOrWhiteSpace(AnonKey)
        && Uri.TryCreate(Url, UriKind.Absolute, out _);
}
