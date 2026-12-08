namespace TP.Domain.Templates;

internal sealed record TemplateFields(string Name, string Template)
{
    public static TemplateFields Parse(string? name, string? template)
    {
        var normalizedName = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            throw new TemplateFieldException(TemplateFieldError.EmptyName);
        }

        if (normalizedName.Length > 100)
        {
            throw new TemplateFieldException(TemplateFieldError.NameTooLong);
        }

        if (HasInvalidNameCharacters(normalizedName))
        {
            throw new TemplateFieldException(TemplateFieldError.InvalidNameCharacters);
        }

        if (template?.Length > 16_384)
        {
            throw new TemplateFieldException(TemplateFieldError.TemplateTooLarge);
        }

        if (string.IsNullOrWhiteSpace(template))
        {
            throw new TemplateFieldException(TemplateFieldError.EmptyTemplate);
        }

        return new TemplateFields(normalizedName, template);
    }

    private static bool HasInvalidNameCharacters(string name) =>
        name.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not (' ' or '-' or '_'));
}
