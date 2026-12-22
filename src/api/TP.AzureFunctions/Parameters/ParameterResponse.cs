using TP.Domain.Templates;

namespace TP.AzureFunctions.Parameters;

public sealed record ParameterResponse(string Name, ParameterType ParameterType)
{
    public static ParameterResponse Map(TemplateParameter parameter) =>
        new(parameter.Name, parameter.ParameterType);
}
