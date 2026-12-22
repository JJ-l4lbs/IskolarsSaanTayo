namespace IskolarsSaanTayo.Web.Services.Map;

/// <summary>
/// Google Maps JS API settings bound from the <c>GoogleMaps</c> section of
/// <c>wwwroot/appsettings.json</c>. The interactive map is disabled until an
/// <see cref="ApiKey"/> is supplied; a blank <see cref="MapId"/> falls back to
/// Google's shared demo map ID.
/// </summary>
public sealed class GoogleMapsOptions
{
    public const string DemoMapId = "DEMO_MAP_ID";

    public string ApiKey { get; set; } = string.Empty;

    public string MapId { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    public string EffectiveMapId => string.IsNullOrWhiteSpace(MapId) ? DemoMapId : MapId.Trim();
}
