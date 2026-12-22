namespace IskolarsSaanTayo.Web.Services.Places;

/// <summary>
/// Read-only access to places with their rating summaries. Implementations
/// never throw for configuration, network, or HTTP failures; they return a
/// descriptive <see cref="PlaceLoadResult"/> instead.
/// </summary>
public interface IPlaceService
{
    /// <summary>Gets whether the backing place data source is configured.</summary>
    bool IsConfigured { get; }

    /// <summary>Loads every place ordered by name.</summary>
    Task<PlaceLoadResult> GetPlacesAsync(CancellationToken cancellationToken = default);
}
