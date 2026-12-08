using Azure;
using Azure.Data.Tables;
using Azure.Data.Tables.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using TP.TableStorage;
using Xunit;

namespace TP.TableStorage.Test;

public sealed class TableStoreInitializerTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task StartAsync_ResourceFlag_ControlsTableCreation(
        bool useUri, bool createResources)
    {
        var connectionKey = useUri ? "TableServiceUri" : "ConnectionString";
        var connectionValue = useUri ? "https://tables.example.test/" : "UseDevelopmentStorage=true";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["TemplateStore:" + connectionKey] = connectionValue,
                ["TemplateStore:CreateResourcesIfMissing"] = createResources.ToString()
            }).Build();
        var services = new ServiceCollection();
        services.AddTableStorage(configuration);
        var tables = new Mock<TableServiceClient>();
        services.AddSingleton(tables.Object);
        using var provider = services.BuildServiceProvider();
        var initializer = Assert.Single(provider.GetServices<IHostedService>());
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;

        tables.Setup(client => client.CreateTableIfNotExistsAsync(It.IsAny<string>(), cancellationToken))
            .ReturnsAsync(Mock.Of<Response<TableItem>>());

        await initializer.StartAsync(cancellationToken);
        await initializer.StopAsync(cancellationToken);

        var expectedCalls = createResources ? Times.Once() : Times.Never();
        tables.Verify(client => client.CreateTableIfNotExistsAsync("Templates", cancellationToken), expectedCalls);
        tables.Verify(client => client.CreateTableIfNotExistsAsync("TemplateParameters", cancellationToken), expectedCalls);
        tables.Verify(client => client.CreateTableIfNotExistsAsync("Images", cancellationToken), expectedCalls);
        tables.VerifyNoOtherCalls();
    }
}
