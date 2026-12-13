using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Images;
using TP.Application.Rendering;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;

namespace TP.AzureFunctions.Images;

public sealed class GetImage(IGetImageHandler? handler = null)
{
    [Function(nameof(GetImage))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "images/{id}/content")]
        HttpRequest request,
        string id,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        if (!RouteId.TryParse(id, out var imageId))
        {
            return ApiErrorResults.ImageRequestInvalid(request);
        }

        if (handler is null)
        {
            return ApiErrorResults.ImageStoreUnavailable(request);
        }

        var image = await handler.HandleAsync(userId, imageId, cancellationToken);
        if (image is null)
        {
            return ApiErrorResults.ImageNotFound(request);
        }

        request.HttpContext.Response.Headers.Append("Access-Control-Expose-Headers", "Content-Disposition");
        return new FileContentResult(image.PngBytes, ImageContentTypes.Png)
        {
            FileDownloadName = image.Filename
        };
    }
}
