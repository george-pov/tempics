using System.Text.Json;
using Xunit;

namespace TP.Api.Tests.Functions;

internal static class ResponseJson
{
    public static JsonElement ToElement(object? response) =>
        JsonSerializer.SerializeToElement(response, JsonSerializerOptions.Web);

    public static void AssertProperties(JsonElement json, params string[] expected)
    {
        var actual = json.EnumerateObject().Select(property => property.Name);
        Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
    }
}
