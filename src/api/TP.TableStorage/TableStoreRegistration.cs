using Azure.Data.Tables;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TP.Application.Images;
using TP.Application.Parameters;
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
                .GetTableClient(TableRepository.TableName));
        services.AddSingleton<ITemplateRepository, TableRepository>();
        services.AddSingleton(provider => new TemplateParameterRepository(
            provider.GetRequiredService<TableServiceClient>().GetTableClient(TemplateParameterRepository.TableName)));
        services.AddSingleton<IParameterRepository>(provider => provider.GetRequiredService<TemplateParameterRepository>());
        services.AddSingleton<IImageRepository>(provider => new ImageRepository(
            provider.GetRequiredService<TableServiceClient>().GetTableClient(ImageRepository.TableName)));
        services.AddHostedService<TableStoreInitializer>();

        return services;
    }
}
