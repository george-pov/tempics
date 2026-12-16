using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Images;
using TP.AzureFunctions.Auth;

namespace TP.AzureFunctions.Images;

public sealed class CreateImage(ICreateImageHandler handler)
{
    [Function(nameof(CreateImage))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "images")]
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        var payload = await CreateImageRequest.ReadAsync(request, cancellationToken);
        var image = await handler.HandleAsync(
            new CreateImageCommand(userId, payload.TemplateId, payload.Values), cancellationToken);

        return new ObjectResult(new ImageSummaryResponse(
            image.Id, image.Filename, image.CreatedUtc, image.TemplateName))
        {
            StatusCode = StatusCodes.Status201Created
        };
    }
}
