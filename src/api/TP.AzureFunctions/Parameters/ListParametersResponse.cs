namespace TP.AzureFunctions.Parameters;

public sealed record ListParametersResponse(IReadOnlyList<ParameterResponse> Items);
