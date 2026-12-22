namespace TP.Domain;

public static class NameValidator
{
    public const int MaxLength = 64;

    public static bool IsValid(string name) => TryParse(name, out var normalized) && name == normalized;

    public static bool TryParse(string? value, out string name, bool allowSpaces = false)
    {
        name = value?.Trim() ?? string.Empty;
        return name.Length is >= 1 and <= MaxLength &&
            char.IsAsciiLetter(name[0]) &&
            name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_' || (allowSpaces && c == ' '));
    }
}
