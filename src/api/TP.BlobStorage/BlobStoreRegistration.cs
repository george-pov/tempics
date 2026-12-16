using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TP.Application.Assets;
using TP.Application.Storage;
using TP.BlobStorage.Assets;

namespace TP.BlobStorage;

public static class BlobStoreRegistration
{
    internal const string AssetContainer = "template-assets";

    public static IServiceCollection AddBlobStorage(
        this IServiceCollection services, IConfiguration configuration, string containerName)
    {
        var client = CreateClient(configuration);
        services.AddSingleton(client.GetBlobContainerClient(containerName));
        services.AddSingleton<IBlobStore, AzureBlobStore>();
        services.AddKeyedSingleton(AssetContainer, client.GetBlobContainerClient(AssetContainer));
        services.AddSingleton<IAssetRepository>(provider =>
            new AzureAssetRepository(provider.GetRequiredKeyedService<BlobContainerClient>(AssetContainer)));

        if (bool.TryParse(configuration["BlobStore:CreateResourcesIfMissing"], out var createResources) &&
            createResources)
        {
            services.AddHostedService<BlobStoreInitializer>();
        }

        return services;
    }

    private static BlobServiceClient CreateClient(IConfiguration configuration)
    {
        var connectionString = configuration["BlobStore:ConnectionString"];
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            // Use a service version supported by the local Azurite release.
            var options = new BlobClientOptions(BlobClientOptions.ServiceVersion.V2025_07_05);
            return new BlobServiceClient(connectionString, options);
        }

        var serviceUri = configuration["BlobStore:BlobServiceUri"];
        if (!Uri.TryCreate(serviceUri, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "Configure BlobStore:ConnectionString or an absolute HTTPS BlobStore:BlobServiceUri.");
        }

        return new BlobServiceClient(uri, new DefaultAzureCredential());
    }
}
