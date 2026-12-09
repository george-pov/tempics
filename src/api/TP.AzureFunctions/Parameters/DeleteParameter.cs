using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Parameters;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;

namespace TP.AzureFunctions.Parameters;

public sealed class DeleteParameter(DeleteParameterHandler handler)
{
    [Function(nameof(DeleteParameter))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "templates/{templateId}/parameters/{parameterId}")]
        HttpRequest request,
        string templateId,
        string parameterId,
        CancellationToken cancellationToken)
    {
        request.HttpContext.Response.Headers.CacheControl = "no-store";

        var userId = ApiCaller.GetUserId(request.HttpContext.User);
        if (!Guid.TryParse(templateId, out var id) || id == Guid.Empty ||
            !Guid.TryParse(parameterId, out var parameter) || parameter == Guid.Empty)
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        if (request.ContentLength > 0 ||
            request.ContentLength is null &&
            await request.Body.ReadAsync(new byte[1], cancellationToken) != 0)
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        var deleted = await handler.HandleAsync(new DeleteParameterCommand(userId, id, parameter), cancellationToken);
        return deleted ? new NoContentResult() : ApiErrorResults.ParameterNotFound(request);
    }
}
