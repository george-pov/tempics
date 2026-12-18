namespace TP.Domain.Templates;

internal sealed record TemplateFields(string Name, TemplateMarkup Markup)
{
    public static TemplateFields Parse(string? name, string? template)
    {
        if (!NameValidator.TryParse(name, out var normalizedName, allowSpaces: true))
        {
            throw new TemplateFieldException(normalizedName.Length switch
            {
                0 => TemplateFieldError.EmptyName,
                > NameValidator.MaxLength => TemplateFieldError.NameTooLong,
                _ => TemplateFieldError.InvalidNameCharacters
            });
        }

        return new TemplateFields(normalizedName, TemplateMarkup.Parse(template));
    }
}
