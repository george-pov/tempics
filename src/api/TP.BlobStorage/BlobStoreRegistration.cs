using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TP.Application.Storage;

namespace TP.BlobStorage;

public static class BlobStoreRegistration
{
    public static bool TryAddBlobStorage(
        this IServiceCollection services, IConfiguration configuration, string containerName)
    {
        var connectionString = configuration["BlobStore:ConnectionString"];
        var serviceUri = configuration["BlobStore:BlobServiceUri"];

        if (string.IsNullOrWhiteSpace(connectionString) && string.IsNullOrWhiteSpace(serviceUri))
        {
            return false;
        }

        services.AddSingleton(_ => CreateContainer(connectionString, serviceUri, containerName));
        services.AddSingleton<IBlobStore, AzureBlobStore>();

        if (bool.TryParse(configuration["BlobStore:CreateResourcesIfMissing"], out var createResources) &&
            createResources)
        {
            services.AddHostedService<BlobStoreInitializer>();
        }

        return true;
    }

    private static BlobContainerClient CreateContainer(
        string? connectionString, string? serviceUri, string containerName)
    {
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            // Use a service version supported by the local Azurite release.
            var options = new BlobClientOptions(BlobClientOptions.ServiceVersion.V2025_07_05);
            return new BlobContainerClient(connectionString, containerName, options);
        }

        if (!Uri.TryCreate(serviceUri, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("BlobStore:BlobServiceUri must be an absolute HTTPS URI.");
        }

        return new BlobServiceClient(uri, new DefaultAzureCredential()).GetBlobContainerClient(containerName);
    }
}
