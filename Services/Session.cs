using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Services;

public static class Session
{
    public enum Role
    {
        Admin,
        User
    }

    private static Admin? _currentAdmin;
    private static User? _currentUser;
    private static Role? _currentRole;
    private static string? _principalId;

    public static void SetAdmin(Admin admin)
    {
        _currentAdmin = admin;
        _currentUser = null;
        _currentRole = Role.Admin;
        _principalId = admin.AdminId;
    }

    public static Admin? GetAdmin() => _currentAdmin;

    public static void SetUser(User user)
    {
        _currentUser = user;
        _currentAdmin = null;
        _currentRole = Role.User;
        _principalId = user.UserId;
    }

    public static User? GetUser() => _currentUser;

    public static Role? GetRole() => _currentRole;

    public static bool IsLoggedIn() => _currentRole != null;

    public static string? GetPrincipalId() => _principalId;

    public static void Clear()
    {
        _currentAdmin = null;
        _currentUser = null;
        _currentRole = null;
        _principalId = null;
    }
}
