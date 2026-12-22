namespace TP.Domain.Templates;

public sealed class TemplateParameter
{
    private TemplateParameter(string name, ParameterType parameterType)
    {
        Name = name;
        ParameterType = parameterType;
    }

    public string Name { get; }
    public ParameterType ParameterType { get; }

    public static TemplateParameter Create(string? name, ParameterType parameterType)
    {
        if (!NameValidator.TryParse(name, out var normalizedName) || !Enum.IsDefined(parameterType))
        {
            throw new ParameterInputException();
        }

        return new TemplateParameter(normalizedName, parameterType);
    }

    public static TemplateParameter Restore(string name, ParameterType parameterType)
    {
        var parameter = Create(name, parameterType);
        if (parameter.Name != name)
        {
            throw new ParameterInputException();
        }

        return parameter;
    }
}
