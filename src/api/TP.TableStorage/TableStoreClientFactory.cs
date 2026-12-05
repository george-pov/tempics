using Azure.Data.Tables;
using Azure.Identity;

namespace TP.TableStorage;

internal static class TableStoreClientFactory
{
    internal static TableServiceClient CreateTableServiceClient(TableStoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return new TableServiceClient(options.ConnectionString);
        }

        return new TableServiceClient(
            new Uri(options.TableServiceUri?.Trim() ?? string.Empty, UriKind.Absolute),
            new DefaultAzureCredential());
    }
}
