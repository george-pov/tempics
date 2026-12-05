using Azure.Data.Tables;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TP.Application.Images;
using TP.Application.Templates;
using TP.TableStorage.Images;
using TP.TableStorage.Templates;

namespace TP.TableStorage;

public static class TableStoreRegistration
{
    public static IServiceCollection AddTableStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<TableStoreOptions>()
            .Bind(configuration.GetSection(TableStoreOptions.SectionName));

        services.AddSingleton(provider =>
            TableStoreClientFactory.CreateTableServiceClient(
                provider.GetRequiredService<IOptions<TableStoreOptions>>().Value));
        services.AddSingleton(provider =>
            provider.GetRequiredService<TableServiceClient>()
                .GetTableClient(TableTemplateRepository.TableName));
        services.AddSingleton<ITemplateRepository, TableTemplateRepository>();
        services.AddSingleton<IImageRepository>(provider => new TableImageRepository(
            provider.GetRequiredService<TableServiceClient>().GetTableClient(TableImageRepository.TableName)));
        services.AddHostedService<TableStoreInitializer>();

        return services;
    }
}
