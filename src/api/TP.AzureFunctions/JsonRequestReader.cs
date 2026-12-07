using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;

namespace TP.AzureFunctions;

internal static class JsonRequestReader
{
    private static readonly JsonSerializerOptions RequestJson = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static async Task<(TRequest? Payload, bool TooLarge)> ReadAsync<TRequest>(
        HttpRequest request,
        CancellationToken cancellationToken,
        int maxBodyBytes = 128 * 1024)
        where TRequest : class
    {
        if (request.ContentLength > maxBodyBytes)
        {
            return (null, true);
        }

        using var body = new MemoryStream();
        var buffer = new byte[Math.Min(8192, maxBodyBytes)];
        while (true)
        {
            var count = await request.Body.ReadAsync(buffer, cancellationToken);
            if (count == 0)
            {
                break;
            }

            if (body.Length + count > maxBodyBytes)
            {
                return (null, true);
            }

            body.Write(buffer, 0, count);
        }

        body.Position = 0;
        var payload = await JsonSerializer.DeserializeAsync<TRequest>(
            body, RequestJson, cancellationToken);
        return (payload, false);
    }
}
