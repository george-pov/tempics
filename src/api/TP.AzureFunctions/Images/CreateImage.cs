using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Images;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;

namespace TP.AzureFunctions.Images;

public sealed class CreateImage(ICreateImageHandler? handler = null)
{
    [Function(nameof(CreateImage))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "images")]
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        var (payload, tooLarge) = await JsonRequestReader.ReadAsync<CreateImageRequest>(
            request, cancellationToken);
        if (tooLarge)
        {
            return ApiErrorResults.ImageRequestTooLarge(request);
        }

        if (payload is null || payload.TemplateId == Guid.Empty ||
            payload.Values?.Any(item => item is null) == true)
        {
            return ApiErrorResults.ImageRequestInvalid(request);
        }

        if (handler is null)
        {
            return ApiErrorResults.ImageUnavailable(request);
        }

        var values = payload.Values?
            .Select(item => new ParameterValue(item.ParameterId, item.Value))
            .ToArray() ?? [];
        var image = await handler.HandleAsync(
            new CreateImageCommand(userId, payload.TemplateId, values), cancellationToken);

        return new ObjectResult(new ImageSummaryResponse(
            image.Id, image.Filename, image.CreatedUtc, image.TemplateName))
        {
            StatusCode = StatusCodes.Status201Created
        };
    }
}
