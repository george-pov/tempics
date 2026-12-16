using TP.Domain.Templates;

namespace TP.AzureFunctions.Parameters;

public sealed record CreateParameterRequest(string? Name, ParameterType? ParameterType);
