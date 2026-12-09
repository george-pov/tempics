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
        request.HttpContext.Response.Headers.CacheControl = "no-store";

        var userId = ApiCaller.GetUserId(request.HttpContext.User);
        if (!Guid.TryParse(templateId, out var id) || id == Guid.Empty)
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        var (payload, tooLarge) = await JsonRequestReader.ReadAsync<ParameterRequest>(
            request, cancellationToken, maxBodyBytes: 4096);
        if (tooLarge)
        {
            return ApiErrorResults.ParameterTooLarge(request);
        }

        if (payload is null)
        {
            return ApiErrorResults.ParameterInvalid(request);
        }

        var parameter = await handler.HandleAsync(
            new CreateParameterCommand(userId, id, payload.Name), cancellationToken);
        return new CreatedResult($"/api/templates/{id:D}/parameters/{parameter.Id:D}",
            new ParameterResponse(parameter.Id, parameter.Name));
    }
}
