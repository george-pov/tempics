using Azure.Storage.Blobs;
using Microsoft.Extensions.Hosting;

namespace TP.BlobStorage;

internal sealed class BlobStoreInitializer(BlobContainerClient container) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken) =>
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
