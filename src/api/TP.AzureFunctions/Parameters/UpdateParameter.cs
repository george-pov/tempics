using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Parameters;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;
using TP.Domain;

namespace TP.AzureFunctions.Parameters;

public sealed class UpdateParameter(UpdateParameterHandler handler)
{
    [Function(nameof(UpdateParameter))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "templates/{templateId}/parameters/{parameterName}")]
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

        var (payload, tooLarge) = await JsonRequestReader.ReadAsync<UpdateParameterRequest>(
            request, cancellationToken, maxBodyBytes: 4096);
        if (tooLarge)
        {
            return ApiErrorResults.ParameterTooLarge(request);
        }

        if (payload?.Name is null)
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        var updated = await handler.HandleAsync(
            new UpdateParameterCommand(userId, id, parameterName, payload.Name, payload.ParameterType), cancellationToken);
        return updated is null
            ? ApiErrorResults.ParameterNotFound(request)
            : new OkObjectResult(ParameterResponse.Map(updated));
    }
}
