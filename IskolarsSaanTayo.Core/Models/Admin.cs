namespace IskolarsSaanTayo.Models;

public class Admin
{
    public string AdminId { get; }
    public string Username { get; set; }
    public string Password { get; set; }
    public string AdminCode { get; set; }
    public string Email { get; set; }

    public Admin(string adminId, string username, string password, string adminCode, string email)
    {
        AdminId = adminId;
        Username = username;
        Password = password;
        AdminCode = adminCode;
        Email = email;
    }
}
