namespace TP.Domain.Templates;

public sealed record TemplateMarkup
{
    public const int MaxLength = 32_768;

    private TemplateMarkup(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static TemplateMarkup Parse(string? axaml)
    {
        if (axaml?.Length > MaxLength)
        {
            throw new TemplateFieldException(TemplateFieldError.TemplateTooLarge);
        }

        if (string.IsNullOrWhiteSpace(axaml))
        {
            throw new TemplateFieldException(TemplateFieldError.EmptyTemplate);
        }

        return new TemplateMarkup(axaml);
    }
}
