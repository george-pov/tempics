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
        if (name is not { Length: >= 1 and <= 64 } ||
            !char.IsAsciiLetter(name[0]) ||
            name.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_'))
        {
            throw new ParameterInputException();
        }

        return new TemplateParameter(id, name);
    }

    public static TemplateParameter Restore(Guid id, string name) => new(id, name);
}
