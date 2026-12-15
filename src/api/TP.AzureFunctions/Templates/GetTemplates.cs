using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using TP.Application.Templates;
using TP.AzureFunctions.Auth;

namespace TP.AzureFunctions.Templates;

public sealed class GetTemplates(ListTemplatesHandler handler)
{
    [Function(nameof(GetTemplates))]
    public async Task<IActionResult> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "templates")]
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var userId = ApiCaller.GetUserId(request);
        var result = await handler.HandleAsync(
            new ListTemplatesQuery(userId),
            cancellationToken);
        return new OkObjectResult(new GetTemplatesResponse(
            result.Items.Select(item => new TemplateSummaryResponse(item.Id, item.Name)).ToArray()));
    }
}
