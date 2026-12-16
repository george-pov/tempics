using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;
using TP.Application.Assets;

namespace TP.AzureFunctions.Assets;

internal sealed record CreateAssetRequest(string Key, byte[] ImageBytes)
{
    private const int MaxRequestBytes = CreateAssetHandler.MaxImageBytes + 16 * 1024;

    public static async Task<CreateAssetRequest> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        ValidateHeaders(request);
        await BufferRequestAsync(request, cancellationToken);
        var form = await ReadFormAsync(request, cancellationToken);
        var imageBytes = await ReadFileAsync(GetFile(form), cancellationToken);
        return new CreateAssetRequest(form["key"].ToString(), imageBytes);
    }

    private static void ValidateHeaders(HttpRequest request)
    {
        if (request.ContentLength > MaxRequestBytes)
        {
            throw new AssetInputException(AssetInputError.TooLarge);
        }

        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var type) ||
            !type.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            throw new AssetInputException(AssetInputError.Unsupported);
        }
    }

    private static async Task BufferRequestAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        // Bound the entire multipart body even when the caller omits Content-Length.
        var buffer = new byte[8192];
        request.EnableBuffering(MaxRequestBytes + buffer.Length);
        var body = request.Body;
        while (await body.ReadAsync(buffer, cancellationToken) > 0)
        {
            if (body.Position > MaxRequestBytes)
            {
                throw new AssetInputException(AssetInputError.TooLarge);
            }
        }

        body.Position = 0;
    }

    private static async Task<IFormCollection> ReadFormAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var options = new FormOptions { ValueCountLimit = 2 };
            return await request.ReadFormAsync(options, cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException)
        {
            throw new AssetInputException();
        }
    }

    private static IFormFile GetFile(IFormCollection form)
    {
        if (form.Count != 1 || form["key"].Count != 1 ||
            form.Files.Count != 1 || form.Files["file"] is not { Length: > 0 } file)
        {
            throw new AssetInputException();
        }

        if (file.Length > CreateAssetHandler.MaxImageBytes)
        {
            throw new AssetInputException(AssetInputError.TooLarge);
        }

        return file;
    }

    private static async Task<byte[]> ReadFileAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var imageBytes = new byte[file.Length];
        using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(imageBytes, cancellationToken);
        return imageBytes;
    }
}
