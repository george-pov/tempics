using TP.Domain.Templates;

namespace TP.AzureFunctions.Parameters;

public sealed record ParameterResponse(Guid Id, string Name, ParameterType ParameterType)
{
    public static ParameterResponse Map(TemplateParameter parameter) =>
        new(parameter.Id, parameter.Name, parameter.ParameterType);
}
