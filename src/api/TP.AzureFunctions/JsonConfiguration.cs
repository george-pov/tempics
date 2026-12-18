using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using TP.Domain.Templates;

namespace TP.AzureFunctions;

public static class JsonConfiguration
{
    private static readonly JsonStringEnumConverter<ParameterType> ParameterTypes =
        new(JsonNamingPolicy.CamelCase, allowIntegerValues: false);

    internal static JsonSerializerOptions RequestOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { ParameterTypes }
    };

    internal static JsonSerializerOptions PreviewOptions { get; } = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        MaxDepth = 4
    };

    public static void ConfigureResponses(JsonOptions options) =>
        options.JsonSerializerOptions.Converters.Add(ParameterTypes);
}
