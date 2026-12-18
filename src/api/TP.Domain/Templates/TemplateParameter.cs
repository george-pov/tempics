namespace TP.Domain.Templates;

public sealed class TemplateParameter
{
    private TemplateParameter(Guid id, string name, ParameterType parameterType)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        if (!Enum.IsDefined(parameterType))
        {
            throw new ParameterInputException();
        }

        Id = id;
        Name = name;
        ParameterType = parameterType;
    }

    public Guid Id { get; }
    public string Name { get; }
    public ParameterType ParameterType { get; }

    public static TemplateParameter Create(Guid id, string? name, ParameterType parameterType) =>
        new(id, ParseName(name), parameterType);

    public static TemplateParameter Restore(Guid id, string name, ParameterType parameterType) =>
        new(id, name, parameterType);

    private static string ParseName(string? name)
    {
        if (!NameValidator.TryParse(name, out var normalizedName))
        {
            throw new ParameterInputException();
        }

        return normalizedName;
    }
}
