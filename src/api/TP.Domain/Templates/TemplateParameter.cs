namespace TP.Domain.Templates;

public sealed class TemplateParameter
{
    private TemplateParameter(Guid id, string name)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        Id = id;
        Name = name;
    }

    public Guid Id { get; }
    public string Name { get; }

    public static TemplateParameter Create(Guid id, string? name)
    {
        if (!NameValidator.TryParse(name, out var normalizedName))
        {
            throw new ParameterInputException();
        }

        return new TemplateParameter(id, normalizedName);
    }

    public static TemplateParameter Restore(Guid id, string name) => new(id, name);
}
