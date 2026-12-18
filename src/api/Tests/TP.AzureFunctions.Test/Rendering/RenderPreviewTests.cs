using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Assets;
using TP.Application.Rendering;
using TP.AzureFunctions.Rendering;
using TP.Domain.Assets;
using Xunit;

namespace TP.AzureFunctions.Test.Rendering;

public sealed class RenderPreviewTests
{
    [Fact]
    public async Task RunAsync_AssetReference_RendersWithCallerAsset()
    {
        var owner = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        const string markup = """
            <Image xmlns="https://github.com/avaloniaui" Source="{DynamicResource Asset_Logo}" />
            """;
        var request = HttpTestRequest.SignedIn(JsonSerializer.Serialize(new { template = markup }), userId: owner);
        byte[] logo = [1, 2, 3];
        var assets = new Mock<IAssetRepository>(MockBehavior.Strict);
        assets.Setup(store => store.FindAsync(owner, AssetKey.Parse("Logo"), token))
            .ReturnsAsync(new AssetContent(logo, "image/png"));
        var renderer = new Mock<IAxamlRenderer>(MockBehavior.Strict);
        renderer.Setup(r => r.RenderAsync(It.IsAny<ReadOnlyMemory<byte>>(),
                It.Is<IReadOnlyDictionary<string, byte[]>>(map => map.Count == 1 && map["Asset_Logo"] == logo), token))
            .ReturnsAsync(new RenderImageResult([4, 5]));
        var handler = new RenderPreviewHandler(new ImageResourceResolver(assets.Object), renderer.Object);

        var response = await new RenderPreview(handler).RunAsync(request.Request, token);

        var result = Assert.IsType<FileContentResult>(response);
        Assert.Equal("image/png", result.ContentType);
        Assert.Equal(new byte[] { 4, 5 }, result.FileContents);
    }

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

    [Fact]
    public async Task RunAsync_BodyAtLimit_ReturnsPreview()
    {
        var token = TestContext.Current.CancellationToken;
        var json = JsonSerializer.Serialize(new { template = "<Border />".PadRight(32_768) });
        var context = HttpTestRequest.SignedIn(json.PadRight(128 * 1024));
        var renderer = new Mock<IAxamlRenderer>();
        renderer.Setup(r => r.RenderAsync(It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<IReadOnlyDictionary<string, byte[]>>(), token))
            .ReturnsAsync(new RenderImageResult([1]));
        var resources = new ImageResourceResolver(Mock.Of<IAssetRepository>());
        var handler = new RenderPreviewHandler(resources, renderer.Object);

        var response = await new RenderPreview(handler).RunAsync(context.Request, token);

        Assert.IsType<FileContentResult>(response);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(128 * 1024 + 1L)]
    public async Task RunAsync_OversizedBody_RejectsWhileReadingOrFromLength(long? contentLength)
    {
        var context = HttpTestRequest.Create(
            body: contentLength is null ? new string('x', 128 * 1024 + 1) : "{}",
            contentLength: contentLength);

        var result = await new RenderPreview(null!).RunAsync(
            context.Request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public void RunAsync_Trigger_UsesPostPreviewRouteAndBearerAuth() =>
        HttpTriggerAssert.Matches<RenderPreview>(nameof(RenderPreview.RunAsync), "post", "renders/preview");
}
