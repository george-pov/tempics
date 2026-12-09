namespace TP.AzureFunctions;

internal static class RouteId
{
    public static bool TryParse(string? value, out Guid id) =>
        Guid.TryParse(value, out id) && id != Guid.Empty;
}
