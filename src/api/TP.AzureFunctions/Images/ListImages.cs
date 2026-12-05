using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Images;
using TP.AzureFunctions.Auth;

namespace TP.AzureFunctions.Images;

public sealed class ListImages(IImageRepository repository)
{
    [Function(nameof(ListImages))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "images")]
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        request.HttpContext.Response.Headers.CacheControl = "no-store";

        var userId = TemplateCaller.GetUserId(request.HttpContext.User);
        var images = await repository.ListAsync(userId, cancellationToken);
        var items = images.Select(image => new ImageSummaryResponse(
            image.Id, image.Filename, image.CreatedUtc, image.TemplateName)).ToList();

        return new OkObjectResult(new ListImagesResponse(items));
    }
}
