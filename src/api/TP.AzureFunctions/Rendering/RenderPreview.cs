using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Rendering;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;
using TP.Domain.Assets;

namespace TP.AzureFunctions.Rendering;

public sealed class RenderPreview(RenderPreviewHandler handler)
{
    [Function("RenderPreview")]
    public async Task<IActionResult> RunAsync(
        // BearerTokenMiddleware enforces Entra authentication instead of a Functions key.
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "renders/preview")]
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var (payload, tooLarge) = await JsonRequestReader.ReadAsync<RenderPreviewRequest>(
            request, cancellationToken, options: JsonConfiguration.PreviewOptions);
        if (tooLarge)
        {
            return ApiErrorResults.PreviewTooLarge(request);
        }

        if (payload is null)
        {
            return ApiErrorResults.PreviewInvalid(request);
        }

        var query = new RenderPreviewQuery(ApiCaller.GetUserId(request), payload.Template);
        var result = await handler.HandleAsync(query, cancellationToken);
        return new FileContentResult(result.PngBytes, ImageContentTypes.Png);
    }
}
