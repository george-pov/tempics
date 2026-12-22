using System.Text.Json;
using System.Text.Json.Serialization;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.Domain.Templates;

namespace TP.TableStorage.Templates;

internal static class ParameterJson
{
    // An Azure Table string property holds at most 64 KiB of UTF-16.
    private const int MaxLength = 32_768;
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Strict)
    {
        // Older entries also include an ID. Only name and type are persisted now.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter<ParameterType>(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    private sealed record Entry(string Name, ParameterType ParameterType);

    public static string Serialize(IReadOnlyList<TemplateParameter> parameters)
    {
        var entries = parameters.Select(item => new Entry(item.Name, item.ParameterType));
        var json = JsonSerializer.Serialize(entries, Options);
        if (json.Length > MaxLength)
        {
            throw new ParameterSizeException();
        }

        return json;
    }

    public static IReadOnlyList<TemplateParameter> Deserialize(string? json)
    {
        if (json is null)
        {
            return [];
        }

        var entries = JsonSerializer.Deserialize<Entry[]>(json, Options) ?? throw new TemplateUnavailableException();
        return entries.Select(entry => entry is null
            ? throw new TemplateUnavailableException()
            : TemplateParameter.Restore(entry.Name, entry.ParameterType)).ToArray();
    }
}
