using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;
using TP.Application.Assets;

namespace TP.AzureFunctions;

internal static class ImageUploadReader
{
    public static async Task<IFormCollection> ReadFormAsync(
        HttpRequest request, int maxRequestBytes, CancellationToken cancellationToken,
        FormOptions? options = null)
    {
        ValidateHeaders(request, maxRequestBytes);
        await BufferRequestAsync(request, maxRequestBytes, cancellationToken);
        try
        {
            return await request.ReadFormAsync(options ?? new FormOptions(), cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException)
        {
            throw new AssetInputException();
        }
    }

    private static void ValidateHeaders(HttpRequest request, int maxRequestBytes)
    {
        if (request.ContentLength > maxRequestBytes)
        {
            throw new AssetInputException(AssetInputError.TooLarge);
        }

        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var type) ||
            !type.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            throw new AssetInputException(AssetInputError.Unsupported);
        }
    }

    private static async Task BufferRequestAsync(
        HttpRequest request, int maxRequestBytes, CancellationToken cancellationToken)
    {
        // Bound the entire multipart body even when the caller omits Content-Length.
        var buffer = new byte[8192];
        request.EnableBuffering(maxRequestBytes + buffer.Length);
        var body = request.Body;
        while (await body.ReadAsync(buffer, cancellationToken) > 0)
        {
            if (body.Position > maxRequestBytes)
            {
                throw new AssetInputException(AssetInputError.TooLarge);
            }
        }

        body.Position = 0;
    }

    public static async Task<byte[]> ReadFileAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            throw new AssetInputException();
        }

        if (file.Length > CreateAssetHandler.MaxImageBytes)
        {
            throw new AssetInputException(AssetInputError.TooLarge);
        }

        var imageBytes = new byte[file.Length];
        using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(imageBytes, cancellationToken);
        return imageBytes;
    }
}
