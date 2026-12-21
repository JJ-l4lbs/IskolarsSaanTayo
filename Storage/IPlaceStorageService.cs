using System.Collections.Generic;
using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Storage;

public interface IPlaceStorageService
{
    List<Place> LoadAll();
    Place? LoadById(string placeId);
    void Save(Place place);
    void Update(Place place);
    void Delete(string placeId);
}
