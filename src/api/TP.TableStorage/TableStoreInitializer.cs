using Azure.Data.Tables;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TP.TableStorage.Images;
using TP.TableStorage.Templates;

namespace TP.TableStorage;

internal sealed class TableStoreInitializer(
    TableServiceClient serviceClient,
    IOptions<TableStoreOptions> options) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.CreateResourcesIfMissing)
        {
            return;
        }

        await serviceClient.CreateTableIfNotExistsAsync(
            TableRepository.TableName,
            cancellationToken);
        await serviceClient.CreateTableIfNotExistsAsync(
            TemplateParameterRepository.TableName,
            cancellationToken);
        await serviceClient.CreateTableIfNotExistsAsync(
            ImageRepository.TableName,
            cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
