using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using TP.Application.Assets;

namespace TP.AzureFunctions.Assets;

internal sealed record CreateAssetRequest(string Key, byte[] ImageBytes)
{
    private const int MaxRequestBytes = CreateAssetHandler.MaxImageBytes + 16 * 1024;

    public static async Task<CreateAssetRequest> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var form = await ImageUploadReader.ReadFormAsync(
            request, MaxRequestBytes, cancellationToken, new FormOptions { ValueCountLimit = 2 });
        if (form.Count != 1 || form["key"].Count != 1 ||
            form.Files.Count != 1 || form.Files["file"] is not { } file)
        {
            throw new AssetInputException();
        }

        var imageBytes = await ImageUploadReader.ReadFileAsync(file, cancellationToken);
        return new CreateAssetRequest(form["key"].ToString(), imageBytes);
    }
}
