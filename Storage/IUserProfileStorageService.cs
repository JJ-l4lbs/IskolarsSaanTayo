using IskolarsSaanTayo.Models.UserDataModels;

namespace IskolarsSaanTayo.Storage;

public interface IUserProfileStorageService
{
    UserProfile Load(string userId);
    void Save(string userId, UserProfile profile);
}
