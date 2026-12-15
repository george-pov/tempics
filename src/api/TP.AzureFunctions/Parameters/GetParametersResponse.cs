namespace TP.AzureFunctions.Parameters;

public sealed record GetParametersResponse(IReadOnlyList<ParameterResponse> Items);
