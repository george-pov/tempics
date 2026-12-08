using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Images;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;

namespace TP.AzureFunctions.Images;

public sealed class DeleteImage(DeleteImageHandler? handler = null)
{
    [Function(nameof(DeleteImage))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "images/{id}")]
        HttpRequest request,
        string id,
        CancellationToken cancellationToken)
    {
        request.HttpContext.Response.Headers.CacheControl = "no-store";

        var userId = ApiCaller.GetUserId(request.HttpContext.User);
        if (!Guid.TryParse(id, out var imageId) || imageId == Guid.Empty)
        {
            return ApiErrorResults.ImageRequestInvalid(request);
        }

        if (handler is null)
        {
            return ApiErrorResults.ImageStoreUnavailable(request);
        }

        var deleted = await handler.HandleAsync(userId, imageId, cancellationToken);
        return deleted ? new NoContentResult() : ApiErrorResults.ImageNotFound(request);
    }
}
