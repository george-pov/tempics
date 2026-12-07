using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TP.AzureFunctions.Rendering;
using Xunit;

namespace TP.AzureFunctions.Test.Rendering;

public sealed class RenderPreviewTests
{
    [Theory]
    [InlineData("{not-json")]
    [InlineData("{}")]
    [InlineData("{\"template\":\"text\",\"userId\":\"evil\"}")]
    [InlineData("{\"template\":\"one\",\"template\":\"two\"}")]
    [InlineData("{\"Template\":\"text\"}")]
    [InlineData("{\"template\":3}")]
    public async Task RunAsync_MalformedOrUnknownJson_RejectsBeforeRender(string json)
    {
        var context = HttpTestRequest.Create(json);

        await Assert.ThrowsAnyAsync<JsonException>(() =>
            new RenderPreview(null!).RunAsync(context.Request, CancellationToken.None));
    }

    [Fact]
    public async Task RunAsync_NullPayload_ReturnsSafeBadRequestWithoutRender()
    {
        var context = HttpTestRequest.Create("null");

        var result = await new RenderPreview(null!).RunAsync(
            context.Request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_RejectedBody_DisablesCaching(bool oversized)
    {
        var context = HttpTestRequest.Create(oversized ? new string('x', 2_049) : "null");

        await new RenderPreview(null!).RunAsync(context.Request, CancellationToken.None);

        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(2_049L)]
    public async Task RunAsync_OversizedBody_RejectsWhileReadingOrFromLength(long? contentLength)
    {
        var context = HttpTestRequest.Create(new string('x', 2_049), contentLength: contentLength);

        var result = await new RenderPreview(null!).RunAsync(
            context.Request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public void RunAsync_Trigger_UsesPostPreviewRouteAndBearerAuth() =>
        HttpTriggerAssert.Matches<RenderPreview>(nameof(RenderPreview.RunAsync), "post", "renders/preview");
}
