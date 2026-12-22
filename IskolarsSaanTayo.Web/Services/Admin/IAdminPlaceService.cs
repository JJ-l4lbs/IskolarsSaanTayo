namespace IskolarsSaanTayo.Web.Services.Admin;

/// <summary>
/// Admin-only CRUD operations for places and image uploads to Supabase Storage.
/// </summary>
public interface IAdminPlaceService
{
    bool IsConfigured { get; }

    Task<AdminPlaceMutationResult> CreatePlaceAsync(
        PlaceUpsertRequest request,
        CancellationToken cancellationToken = default);

    Task<AdminPlaceMutationResult> UpdatePlaceAsync(
        string placeId,
        PlaceUpsertRequest request,
        CancellationToken cancellationToken = default);

    Task<AdminPlaceDeleteResult> DeletePlaceAsync(
        string placeId,
        CancellationToken cancellationToken = default);

    Task<PlaceImageUploadResult> UploadPlaceImageAsync(
        byte[] content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);
}
