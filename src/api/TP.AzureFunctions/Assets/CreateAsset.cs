using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Assets;
using TP.AzureFunctions.Auth;

namespace TP.AzureFunctions.Assets;

public sealed class CreateAsset(CreateAssetHandler handler)
{
    [Function(nameof(CreateAsset))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "assets")]
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        var upload = await CreateAssetRequest.ReadAsync(request, cancellationToken);
        var asset = await handler.HandleAsync(userId, upload.Key, upload.ImageBytes, cancellationToken);
        return new ObjectResult(AssetSummaryResponse.Map(asset)) { StatusCode = StatusCodes.Status201Created };
    }
}
