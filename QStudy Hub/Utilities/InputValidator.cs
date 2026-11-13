using System.Net.Mail;
using System.Text.RegularExpressions;

namespace QStudy_Hub.Utilities;

public static class InputValidator
{
    public static string Required(string? value, string field, int maxLength = 500)
    {
        var result = value?.Trim() ?? string.Empty;
        if (result.Length == 0) throw new ArgumentException($"{field} is required.");
        if (result.Length > maxLength) throw new ArgumentException($"{field} cannot exceed {maxLength} characters.");
        return result;
    }

    public static string Email(string? value)
    {
        var result = Required(value, "Email", 190);
        try { _ = new MailAddress(result); return result.ToLowerInvariant(); }
        catch (FormatException) { throw new ArgumentException("Enter a valid email address."); }
    }

    public static string Username(string? value)
    {
        var result = Required(value, "Username", 50);
        if (!Regex.IsMatch(result, "^[A-Za-z0-9_]{3,50}$")) throw new ArgumentException("Username must contain 3-50 letters, numbers, or underscores.");
        return result;
    }

    public static DateTime FutureOrToday(DateTime value, string field) => value.Date < DateTime.Today ? throw new ArgumentException($"{field} cannot be in the past.") : value;
}
