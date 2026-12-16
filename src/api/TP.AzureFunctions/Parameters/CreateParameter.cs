using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Parameters;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;

namespace TP.AzureFunctions.Parameters;

public sealed class CreateParameter(CreateParameterHandler handler)
{
    [Function(nameof(CreateParameter))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "templates/{templateId}/parameters")]
        HttpRequest request,
        string templateId,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        if (!RouteId.TryParse(templateId, out var id))
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        var (payload, tooLarge) = await JsonRequestReader.ReadAsync<CreateParameterRequest>(
            request, cancellationToken, maxBodyBytes: 4096);
        if (tooLarge)
        {
            return ApiErrorResults.ParameterTooLarge(request);
        }

        if (payload is null || payload.Name is null || payload.ParameterType is null)
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        var parameter = await handler.HandleAsync(
            new CreateParameterCommand(userId, id, payload.Name, payload.ParameterType.Value), cancellationToken);
        return new CreatedResult($"/api/templates/{id:D}/parameters/{parameter.Id:D}",
            ParameterResponse.Map(parameter));
    }
}
