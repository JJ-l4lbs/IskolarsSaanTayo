namespace IskolarsSaanTayo.Validation;

public static class EmailValidator
{
    public static bool IsValid(string? email)
    {
        if (email == null)
        {
            return false;
        }

        string trimmed = email.Trim();

        if (trimmed.Length == 0)
        {
            return false;
        }

        if (trimmed.Contains(' '))
        {
            return false;
        }

        int atIndex = trimmed.IndexOf('@');
        if (atIndex == -1 || atIndex != trimmed.LastIndexOf('@'))
        {
            return false;
        }

        if (atIndex == 0)
        {
            return false;
        }

        int dotIndex = trimmed.LastIndexOf('.');
        if (dotIndex == -1 || dotIndex < atIndex + 2)
        {
            return false;
        }

        if (dotIndex == trimmed.Length - 1)
        {
            return false;
        }

        return true;
    }
}
