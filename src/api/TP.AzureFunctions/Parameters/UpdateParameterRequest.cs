using TP.Domain.Templates;

namespace TP.AzureFunctions.Parameters;

public sealed record UpdateParameterRequest(string? Name, ParameterType? ParameterType);
