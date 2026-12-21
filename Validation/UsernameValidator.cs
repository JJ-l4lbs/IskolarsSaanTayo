namespace IskolarsSaanTayo.Validation;

public static class UsernameValidator
{
    public static string? Normalize(string? username)
    {
        return username?.Trim().ToLowerInvariant();
    }

    public static bool IsValid(string? username)
    {
        if (username == null)
        {
            return false;
        }

        string normalized = Normalize(username)!;

        if (normalized.Length < 3 || normalized.Length > 8)
        {
            return false;
        }

        if (normalized.StartsWith("admin"))
        {
            return false;
        }

        char first = normalized[0];
        if (!IsLetter(first))
        {
            return false;
        }

        foreach (char c in normalized)
        {
            if (!(IsLetter(c) || IsDigit(c)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsLetter(char c) => c >= 'a' && c <= 'z';
    private static bool IsDigit(char c) => c >= '0' && c <= '9';
}
