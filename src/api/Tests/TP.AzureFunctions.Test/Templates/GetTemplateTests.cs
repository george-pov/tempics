using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TP.AzureFunctions.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Templates;

public sealed class GetTemplateTests
{
    [Theory]
    [InlineData("bad-id")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task RunAsync_InvalidId_ReturnsBadRequestWithoutLookup(string id)
    {
        var context = HttpTestRequest.SignedIn();

        var result = await new GetTemplate(null!)
            .RunAsync(context.Request, id, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RunAsync_InvalidId_DisablesCaching()
    {
        var context = HttpTestRequest.SignedIn();

        await new GetTemplate(null!)
            .RunAsync(context.Request, "bad-id", CancellationToken.None);

        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public void RunAsync_Trigger_UsesGetDetailRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<GetTemplate>(nameof(GetTemplate.RunAsync), "get", "templates/{id}");
}
