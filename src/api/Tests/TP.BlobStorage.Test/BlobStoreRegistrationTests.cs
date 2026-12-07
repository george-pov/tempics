using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using TP.Application.Storage;
using Xunit;

namespace TP.BlobStorage.Test;

public sealed class BlobStoreRegistrationTests
{
    [Fact]
    public void TryAddBlobStorage_MissingSettings_SkipsRegistration()
    {
        var services = new ServiceCollection();

        Assert.False(services.TryAddBlobStorage(Mock.Of<IConfiguration>(), "documents"));
        Assert.Empty(services);
    }

    [Theory]
    [InlineData("UseDevelopmentStorage=true", true, "http://127.0.0.1:10000/devstoreaccount1/documents")]
    [InlineData(null, false, "https://example.blob.core.windows.net/documents")]
    public void TryAddBlobStorage_Configured_RegistersNamedContainer(
        string? connectionString, bool bootstrap, string expectedUri)
    {
        var configuration = new Mock<IConfiguration>();
        configuration.SetupGet(value => value["BlobStore:ConnectionString"]).Returns(connectionString);
        configuration.SetupGet(value => value["BlobStore:BlobServiceUri"])
            .Returns("https://example.blob.core.windows.net/");
        configuration.SetupGet(value => value["BlobStore:CreateResourcesIfMissing"]).Returns(bootstrap.ToString());
        var services = new ServiceCollection();

        Assert.True(services.TryAddBlobStorage(configuration.Object, "documents"));

        var descriptor = Assert.Single(services, service => service.ServiceType == typeof(BlobContainerClient));
        var client = Assert.IsType<BlobContainerClient>(descriptor.ImplementationFactory!(Mock.Of<IServiceProvider>()));
        Assert.Equal(new Uri(expectedUri), client.Uri);
        var store = Assert.Single(services, service => service.ServiceType == typeof(IBlobStore));
        Assert.Equal(typeof(AzureBlobStore), store.ImplementationType);
        Assert.Equal(bootstrap, services.Any(service => service.ServiceType == typeof(IHostedService)));
    }
}
