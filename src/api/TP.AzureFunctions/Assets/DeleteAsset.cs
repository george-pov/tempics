using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Assets;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;
using TP.Domain.Assets;

namespace TP.AzureFunctions.Assets;

public sealed class DeleteAsset(DeleteAssetHandler handler)
{
    [Function(nameof(DeleteAsset))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "assets/{key}")]
        HttpRequest request,
        string key,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        var assetKey = AssetKey.Parse(key);
        var deleted = await handler.HandleAsync(userId, assetKey, cancellationToken);
        return deleted ? new NoContentResult() : ApiErrorResults.AssetNotFound(request);
    }
}
