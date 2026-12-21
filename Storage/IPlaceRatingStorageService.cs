using System.Collections.Generic;
using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Storage;

public interface IPlaceRatingStorageService
{
    List<PlaceRating> LoadRatings(string placeId);
    void SaveRatings(string placeId, List<PlaceRating> ratings);
}
