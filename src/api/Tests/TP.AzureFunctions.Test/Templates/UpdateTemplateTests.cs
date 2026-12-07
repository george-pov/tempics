using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TP.AzureFunctions.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Templates;

public sealed class UpdateTemplateTests
{
    [Theory]
    [InlineData("bad-id")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task RunAsync_InvalidId_ReturnsBadRequestWithoutWrite(string id)
    {
        var context = HttpTestRequest.SignedIn("{\"name\":\"X\",\"template\":\"Y\"}");

        var result = await new UpdateTemplate(null!)
            .RunAsync(context.Request, id, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RunAsync_InvalidId_DisablesCaching()
    {
        var context = HttpTestRequest.SignedIn("{\"name\":\"X\",\"template\":\"Y\"}");

        await new UpdateTemplate(null!)
            .RunAsync(context.Request, "bad-id", CancellationToken.None);

        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Theory]
    [InlineData("{broken")]
    [InlineData("{\"name\":\"X\",\"template\":\"A\",\"userId\":\"evil\"}")]
    public async Task RunAsync_InvalidJson_ThrowsWithoutWrite(string json)
    {
        var context = HttpTestRequest.SignedIn(json);

        await Assert.ThrowsAsync<JsonException>(() =>
            new UpdateTemplate(null!)
                .RunAsync(context.Request, Guid.NewGuid().ToString("D"), CancellationToken.None));
    }

    [Fact]
    public async Task RunAsync_NullPayload_ReturnsBadRequestWithoutWrite()
    {
        var context = HttpTestRequest.SignedIn("null");

        var result = await new UpdateTemplate(null!)
            .RunAsync(context.Request, Guid.NewGuid().ToString("D"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(128 * 1024 + 1L)]
    public async Task RunAsync_ExcessiveBody_ReturnsTooLargeWithoutWrite(long? contentLength)
    {
        var context = HttpTestRequest.SignedIn(
            body: contentLength is null ? new string('x', 128 * 1024 + 1) : "{}",
            contentLength: contentLength);

        var result = await new UpdateTemplate(null!)
            .RunAsync(context.Request, Guid.NewGuid().ToString("D"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RunAsync_Canceled_PropagatesBeforeWrite()
    {
        var context = HttpTestRequest.SignedIn("{\"name\":\"X\",\"template\":\"Y\"}");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new UpdateTemplate(null!)
                .RunAsync(context.Request, Guid.NewGuid().ToString("D"), cancellation.Token));
    }

    [Fact]
    public void RunAsync_Trigger_UsesPutDetailRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<UpdateTemplate>(nameof(UpdateTemplate.RunAsync), "put", "templates/{id}");
}
