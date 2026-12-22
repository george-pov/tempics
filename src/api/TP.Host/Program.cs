using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using TP.Application.Assets;
using TP.Application.Images;
using TP.Application.Parameters;
using TP.Application.Rendering;
using TP.Application.Templates;
using TP.Avalonia.Assets;
using TP.Avalonia.Rendering;
using TP.AzureFunctions;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;
using TP.BlobStorage;
using TP.TableStorage;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();
builder.Services.Configure<JsonOptions>(JsonConfiguration.ConfigureResponses);
builder.UseMiddleware<ApiExceptionMiddleware>();
builder.UseMiddleware<BearerTokenMiddleware>();
builder.Services.AddApiAuth(builder.Configuration);

builder.Services.AddSingleton<AvaloniaRenderHost>();
builder.Services.AddSingleton<IAxamlRenderer, AvaloniaAxamlRenderer>();
builder.Services.AddTransient<ImageResourceResolver>();
builder.Services.AddTransient<RenderPreviewHandler>();

builder.Services.AddTableStorage(builder.Configuration);
builder.Services.AddBlobStorage(builder.Configuration, "generated-images");
builder.Services.AddSingleton<IAssetDecoder, AssetImageDecoder>();
builder.Services.AddTransient<CreateAssetHandler>();
builder.Services.AddTransient<DeleteAssetHandler>();
builder.Services.AddTransient<ListAssetsHandler>();
builder.Services.AddTransient<FindAssetHandler>();
builder.Services.AddTransient<IListImagesHandler, ListImagesHandler>();
builder.Services.AddTransient<ICreateImageHandler, CreateImageHandler>();
builder.Services.AddTransient<IGetImageHandler, GetImageHandler>();
builder.Services.AddTransient<DeleteImageHandler>();

builder.Services.AddTransient<CreateTemplateHandler>();
builder.Services.AddTransient<ListTemplatesHandler>();
builder.Services.AddTransient<FindTemplateHandler>();
builder.Services.AddTransient<UpdateTemplateHandler>();
builder.Services.AddTransient<DeleteTemplateHandler>();
builder.Services.AddTransient<ListParametersHandler>();
builder.Services.AddTransient<CreateParameterHandler>();
builder.Services.AddTransient<UpdateParameterHandler>();
builder.Services.AddTransient<DeleteParameterHandler>();

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

await builder.Build().RunAsync();
