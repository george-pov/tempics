namespace TP.Domain.Templates;

public sealed class TemplateFieldException(TemplateFieldError error)
    : Exception($"Invalid template fields ({error}).")
{
    public TemplateFieldError Error { get; } = error;
}
