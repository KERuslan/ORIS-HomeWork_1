using System.Text.RegularExpressions;

namespace Catan.Controllers;

public static class Validation
{
    public static bool ValidName(string value)
    {
        return Regex.IsMatch(value, @"^[\p{L}\p{N}][\p{L}\p{N} _.-]{1,39}$");
    }

    public static bool ValidSlug(string value)
    {
        return Regex.IsMatch(value, "^[a-z0-9]+(?:-[a-z0-9]+)*$");
    }

    public static string Text(string value, string label, int min, int max)
    {
        if (value.Length < min || value.Length > max)
        {
            throw new ArgumentException($"{label}: от {min} до {max} символов.");
        }
        return value;
    }
}
