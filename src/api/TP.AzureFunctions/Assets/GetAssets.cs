using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Assets;
using TP.AzureFunctions.Auth;

namespace TP.AzureFunctions.Assets;

public sealed class GetAssets(ListAssetsHandler handler)
{
    [Function(nameof(GetAssets))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "assets")]
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        var assets = await handler.HandleAsync(userId, cancellationToken);
        var items = assets.Select(AssetSummaryResponse.Map).ToArray();
        return new OkObjectResult(new GetAssetsResponse(items));
    }
}
