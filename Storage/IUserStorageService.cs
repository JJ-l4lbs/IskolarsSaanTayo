using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Storage;

public interface IUserStorageService
{
    bool UsernameExists(string username);
    bool EmailExists(string email);
    UserData GetUserData(string username);
    void SaveUser(UserData data);
}
