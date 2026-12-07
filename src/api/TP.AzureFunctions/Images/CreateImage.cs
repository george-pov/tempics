using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Images;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;

namespace TP.AzureFunctions.Images;

public sealed class CreateImage(ICreateImageHandler? handler = null)
{
    private const int MaxBodyBytes = 1024;

    [Function(nameof(CreateImage))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "images")]
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        request.HttpContext.Response.Headers.CacheControl = "no-store";

        var userId = TemplateCaller.GetUserId(request.HttpContext.User);
        var (payload, tooLarge) = await JsonRequestReader.ReadAsync<CreateImageRequest>(
            request, cancellationToken, MaxBodyBytes);
        if (tooLarge)
        {
            return ApiErrorResults.ImageRequestTooLarge(request);
        }

        if (payload is null || payload.TemplateId == Guid.Empty)
        {
            return ApiErrorResults.ImageRequestInvalid(request);
        }

        if (handler is null)
        {
            return ApiErrorResults.ImageUnavailable(request);
        }

        var image = await handler.HandleAsync(
            new CreateImageCommand(userId, payload.TemplateId), cancellationToken);

        return new ObjectResult(new ImageSummaryResponse(
            image.Id, image.Filename, image.CreatedUtc, image.TemplateName))
        {
            StatusCode = StatusCodes.Status201Created
        };
    }
}
