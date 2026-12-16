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
    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("http://example.blob.core.windows.net/")]
    public void AddBlobStorage_InvalidSettings_FailsAtRegistration(string? serviceUri)
    {
        var services = new ServiceCollection();
        var configuration = new Mock<IConfiguration>();
        configuration.SetupGet(value => value["BlobStore:BlobServiceUri"]).Returns(serviceUri);

        var error = Assert.Throws<InvalidOperationException>(() =>
            services.AddBlobStorage(configuration.Object, "documents"));
        Assert.Contains("BlobStore:ConnectionString", error.Message);
        Assert.Contains("BlobStore:BlobServiceUri", error.Message);
        Assert.Empty(services);
    }

    [Theory]
    [InlineData("UseDevelopmentStorage=true", true, "http://127.0.0.1:10000/devstoreaccount1/documents")]
    [InlineData(null, false, "https://example.blob.core.windows.net/documents")]
    public void AddBlobStorage_Configured_RegistersNamedContainer(
        string? connectionString, bool bootstrap, string expectedUri)
    {
        var configuration = new Mock<IConfiguration>();
        configuration.SetupGet(value => value["BlobStore:ConnectionString"]).Returns(connectionString);
        configuration.SetupGet(value => value["BlobStore:BlobServiceUri"])
            .Returns("https://example.blob.core.windows.net/");
        configuration.SetupGet(value => value["BlobStore:CreateResourcesIfMissing"]).Returns(bootstrap.ToString());
        var services = new ServiceCollection();

        services.AddBlobStorage(configuration.Object, "documents");

        var descriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(BlobContainerClient) && !service.IsKeyedService);
        var client = Assert.IsType<BlobContainerClient>(descriptor.ImplementationInstance);
        Assert.Equal(new Uri(expectedUri), client.Uri);
        var assetDescriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(BlobContainerClient) && Equals(service.ServiceKey, "template-assets"));
        var assets = Assert.IsType<BlobContainerClient>(assetDescriptor.KeyedImplementationInstance);
        Assert.Equal(new Uri(client.Uri, "template-assets"), assets.Uri);
        var store = Assert.Single(services, service => service.ServiceType == typeof(IBlobStore));
        Assert.Equal(typeof(AzureBlobStore), store.ImplementationType);
        Assert.Equal(bootstrap, services.Any(service => service.ServiceType == typeof(IHostedService)));
    }
}
