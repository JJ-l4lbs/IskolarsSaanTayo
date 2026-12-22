namespace IskolarsSaanTayo.Models;

public class AdminData
{
    public string AdminId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public AdminData()
    {
    }

    public AdminData(string adminId, string username, string password, string email)
    {
        AdminId = adminId;
        Username = username;
        Password = password;
        Email = email;
    }
}
