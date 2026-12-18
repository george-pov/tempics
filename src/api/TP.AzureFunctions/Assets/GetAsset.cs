using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Assets;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;
using TP.Domain.Assets;

namespace TP.AzureFunctions.Assets;

public sealed class GetAsset(FindAssetHandler handler)
{
    private const string KeyHeader = "X-Asset-Key";

    [Function(nameof(GetAsset))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "assets/{key}/content")]
        HttpRequest request,
        string key,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        var assetKey = AssetKey.Parse(key);
        var asset = await handler.HandleAsync(userId, assetKey, cancellationToken);
        if (asset is null)
        {
            return ApiErrorResults.AssetNotFound(request);
        }

        var headers = request.HttpContext.Response.Headers;
        headers[KeyHeader] = assetKey.Value;
        headers.Append("Access-Control-Expose-Headers", KeyHeader);
        return new FileContentResult(asset.ImageBytes, asset.ContentType);
    }
}
