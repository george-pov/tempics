using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TP.AzureFunctions.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Templates;

public sealed class CreateTemplateTests
{
    [Theory]
    [InlineData("{not-json")]
    [InlineData("{\"name\":\"X\",\"template\":\"A\",\"userId\":\"evil\"}")]
    public async Task RunAsync_InvalidJson_ThrowsWithoutWrite(string json)
    {
        var context = HttpTestRequest.SignedIn(json);

        await Assert.ThrowsAsync<JsonException>(() =>
            new CreateTemplate(null!)
                .RunAsync(context.Request, CancellationToken.None));
    }

    [Fact]
    public async Task RunAsync_NullPayload_ReturnsBadRequestWithoutWrite()
    {
        var context = HttpTestRequest.SignedIn("null");

        var result = await new CreateTemplate(null!)
            .RunAsync(context.Request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RunAsync_NullPayload_DisablesCaching()
    {
        var context = HttpTestRequest.SignedIn("null");

        await new CreateTemplate(null!)
            .RunAsync(context.Request, CancellationToken.None);

        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task RunAsync_OversizedBody_RejectsWithoutWrite()
    {
        var context = HttpTestRequest.SignedIn(new string('x', 128 * 1024 + 1));

        var result = await new CreateTemplate(null!)
            .RunAsync(context.Request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RunAsync_Canceled_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var context = HttpTestRequest.SignedIn("{\"name\":\"X\",\"template\":\"Y\"}");
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new CreateTemplate(null!)
                .RunAsync(context.Request, cancellation.Token));
    }

    [Fact]
    public void RunAsync_Trigger_UsesPostTemplatesRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<CreateTemplate>(nameof(CreateTemplate.RunAsync), "post", "templates");
}
