using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Parameters;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;

namespace TP.AzureFunctions.Parameters;

public sealed class RenameParameter(RenameParameterHandler handler)
{
    [Function(nameof(RenameParameter))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "templates/{templateId}/parameters/{parameterId}")]
        HttpRequest request,
        string templateId,
        string parameterId,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        if (!RouteId.TryParse(templateId, out var id) ||
            !RouteId.TryParse(parameterId, out var parameter))
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        var (payload, tooLarge) = await JsonRequestReader.ReadAsync<RenameParameterRequest>(
            request, cancellationToken, maxBodyBytes: 4096);
        if (tooLarge)
        {
            return ApiErrorResults.ParameterTooLarge(request);
        }

        if (payload is null)
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        var renamed = await handler.HandleAsync(
            new RenameParameterCommand(userId, id, parameter, payload.Name), cancellationToken);
        return renamed ? new NoContentResult() : ApiErrorResults.ParameterNotFound(request);
    }
}
