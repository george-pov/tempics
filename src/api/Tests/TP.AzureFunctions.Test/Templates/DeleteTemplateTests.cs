using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TP.AzureFunctions.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Templates;

public sealed class DeleteTemplateTests
{
    [Theory]
    [InlineData("bad-id")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task RunAsync_InvalidId_ReturnsBadRequestWithoutDelete(string id)
    {
        var context = HttpTestRequest.SignedIn("");

        var result = await new DeleteTemplate(null!)
            .RunAsync(context.Request, id, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RunAsync_InvalidId_DisablesCaching()
    {
        var context = HttpTestRequest.SignedIn("");

        await new DeleteTemplate(null!)
            .RunAsync(context.Request, "bad-id", CancellationToken.None);

        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1L)]
    public async Task RunAsync_NonemptyBody_ReturnsBadRequestWithoutDelete(long? contentLength)
    {
        var context = HttpTestRequest.SignedIn("x", contentLength: contentLength);

        var result = await new DeleteTemplate(null!)
            .RunAsync(context.Request, Guid.NewGuid().ToString("D"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RunAsync_CanceledBodyRead_PropagatesBeforeDelete()
    {
        var context = HttpTestRequest.SignedIn("");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new DeleteTemplate(null!)
                .RunAsync(context.Request, Guid.NewGuid().ToString("D"), cancellation.Token));
    }

    [Fact]
    public void RunAsync_Trigger_UsesDeleteDetailRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<DeleteTemplate>(nameof(DeleteTemplate.RunAsync), "delete", "templates/{id}");
}
