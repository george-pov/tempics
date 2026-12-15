using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Images;
using TP.AzureFunctions.Auth;

namespace TP.AzureFunctions.Images;

public sealed class GetImages(IListImagesHandler handler)
{
    [Function(nameof(GetImages))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "images")]
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        var images = await handler.HandleAsync(userId, cancellationToken);
        var items = images.Select(image => new ImageSummaryResponse(
            image.Id, image.Filename, image.CreatedUtc, image.TemplateName)).ToList();

        return new OkObjectResult(new GetImagesResponse(items));
    }
}
