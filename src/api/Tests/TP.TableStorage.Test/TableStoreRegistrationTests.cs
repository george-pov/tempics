using Azure.Data.Tables;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TP.Application.Images;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.TableStorage;
using TP.TableStorage.Images;
using TP.TableStorage.Templates;
using Xunit;

namespace TP.TableStorage.Test;

public sealed class TableStoreRegistrationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AddTableStorage_EitherMode_SelectsConfiguredTable(bool useUri)
    {
        var services = new ServiceCollection();
        services.AddTableStorage(Configuration(
            uri: useUri ? "https://tables.example.test/" : null,
            connectionString: useUri ? null : "UseDevelopmentStorage=true"));
        using var provider = services.BuildServiceProvider();

        var table = provider.GetRequiredService<TableClient>();
        Assert.Equal("Templates", table.Name);
        Assert.Equal(useUri ? "tables.example.test" : "127.0.0.1", table.Uri.Host);
    }

    [Fact]
    public void AddTableStorage_Configured_RegistersTableRepositories()
    {
        var services = new ServiceCollection();
        services.AddTableStorage(Configuration(connectionString: "UseDevelopmentStorage=true"));
        using var provider = services.BuildServiceProvider();

        Assert.IsType<TableRepository>(provider.GetRequiredService<ITemplateRepository>());
        Assert.Same(provider.GetRequiredService<TemplateParameterRepository>(),
            provider.GetRequiredService<IParameterRepository>());
        Assert.IsType<ImageRepository>(provider.GetRequiredService<IImageRepository>());
    }

    [Fact]
    public void AddTableStorage_ConnectionStringWithHostedMarkers_UsesConfiguredMode()
    {
        var services = new ServiceCollection();
        services.AddTableStorage(Configuration(
            connectionString: "UseDevelopmentStorage=true",
            functionsEnvironment: "Production",
            siteName: "tempics-api"));
        using var provider = services.BuildServiceProvider();

        Assert.Equal("127.0.0.1", provider.GetRequiredService<TableClient>().Uri.Host);
    }

    [Fact]
    public void AddTableStorage_BothSettings_UsesConnectionString()
    {
        var services = new ServiceCollection();
        services.AddTableStorage(Configuration(
            uri: "https://tables.example.test/",
            connectionString: "UseDevelopmentStorage=true"));
        using var provider = services.BuildServiceProvider();

        Assert.Equal("127.0.0.1", provider.GetRequiredService<TableClient>().Uri.Host);
    }

    private static IConfiguration Configuration(
        string? uri = null, string? connectionString = null,
        string? functionsEnvironment = null,
        string? siteName = null)
    {
        var values = new Dictionary<string, string?>();
        if (uri is not null)
        {
            values["TemplateStore:TableServiceUri"] = uri;
        }

        if (connectionString is not null)
        {
            values["TemplateStore:ConnectionString"] = connectionString;
        }

        if (functionsEnvironment is not null)
        {
            values["AZURE_FUNCTIONS_ENVIRONMENT"] = functionsEnvironment;
        }

        if (siteName is not null)
        {
            values["WEBSITE_SITE_NAME"] = siteName;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
