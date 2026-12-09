using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Parameters;
using TP.AzureFunctions.Auth;
using TP.AzureFunctions.Errors;

namespace TP.AzureFunctions.Parameters;

public sealed class ListParameters(ListParametersHandler handler)
{
    [Function(nameof(ListParameters))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "templates/{templateId}/parameters")]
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

        var parameters = await handler.HandleAsync(new ListParametersQuery(userId, id), cancellationToken);
        return new OkObjectResult(new ListParametersResponse(
            parameters.Select(parameter => new ParameterResponse(parameter.Id, parameter.Name)).ToArray()));
    }
}
