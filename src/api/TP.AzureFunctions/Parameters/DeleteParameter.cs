using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Parameters;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;
using TP.Domain;

namespace TP.AzureFunctions.Parameters;

public sealed class DeleteParameter(DeleteParameterHandler handler)
{
    [Function(nameof(DeleteParameter))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "templates/{templateId}/parameters/{parameterName}")]
        HttpRequest request,
        string templateId,
        string parameterName,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        if (!RouteId.TryParse(templateId, out var id) || !NameValidator.IsValid(parameterName))
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        if (request.ContentLength > 0 ||
            request.ContentLength is null &&
            await request.Body.ReadAsync(new byte[1], cancellationToken) != 0)
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        var deleted = await handler.HandleAsync(new DeleteParameterCommand(userId, id, parameterName), cancellationToken);
        return deleted ? new NoContentResult() : ApiErrorResults.ParameterNotFound(request);
    }
}
