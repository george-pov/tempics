namespace TP.Domain.Templates;

internal sealed record TemplateFields(string Name, string Template)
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
}
