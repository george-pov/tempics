namespace TP.Domain.Templates;

public sealed class TemplateInputException(TemplateInputError error)
    : Exception($"Invalid template input ({error}).")
{
    public TemplateInputError Error { get; } = error;
}
