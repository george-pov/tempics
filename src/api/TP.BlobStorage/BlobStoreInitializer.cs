using Azure.Storage.Blobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace TP.BlobStorage;

internal sealed class BlobStoreInitializer(
    BlobContainerClient container,
    [FromKeyedServices(BlobStoreRegistration.AssetContainer)] BlobContainerClient assets) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await assets.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
