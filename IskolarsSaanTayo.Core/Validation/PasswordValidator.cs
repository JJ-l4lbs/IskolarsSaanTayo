namespace IskolarsSaanTayo.Validation;

public static class PasswordValidator
{
    public static bool IsValid(string? password)
    {
        if (password == null)
        {
            return false;
        }

        string trimmed = password.Trim();

        if (trimmed.Length == 0)
        {
            return false;
        }

        return trimmed.Length >= 4;
    }
}
