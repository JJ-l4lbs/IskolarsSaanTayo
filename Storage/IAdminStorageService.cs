using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Storage;

public interface IAdminStorageService
{
    AdminData GetAdminData(string username);
    bool UsernameExists(string username);
    bool EmailExists(string email);
    void SaveAdmin(AdminData data);
}
