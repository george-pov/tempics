using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Assets;
using TP.AzureFunctions.Assets;
using TP.Domain.Assets;
using Xunit;

namespace TP.AzureFunctions.Test.Assets;

public sealed class GetAssetTests
{
    private readonly Mock<IAssetRepository> _repository = new(MockBehavior.Strict);
    private readonly GetAsset _function;

    public GetAssetTests()
    {
        _function = new GetAsset(new FindAssetHandler(_repository.Object));
    }

    [Fact]
    public void RunAsync_Trigger_UsesContentRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<GetAsset>(nameof(GetAsset.RunAsync), "get", "assets/{key}/content");

    [Fact]
    public async Task RunAsync_SameKey_ReturnsEachOwnersImageAndKey()
    {
        var token = TestContext.Current.CancellationToken;
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var png = new AssetContent([1, 2], "image/png");
        var jpeg = new AssetContent([3, 4], "image/jpeg");
        var key = AssetKey.Parse("Logo");
        _repository.Setup(r => r.FindAsync(first, key, token)).ReturnsAsync(png);
        _repository.Setup(r => r.FindAsync(second, key, token)).ReturnsAsync(jpeg);

        foreach (var (owner, asset) in new[] { (first, png), (second, jpeg) })
        {
            var context = HttpTestRequest.SignedIn(userId: owner);
            var result = await _function.RunAsync(context.Request, " Logo ", token);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(asset.ImageBytes, file.FileContents);
            Assert.Equal(asset.ContentType, file.ContentType);
            Assert.Empty(file.FileDownloadName);
            Assert.Equal("Logo", context.Response.Headers["X-Asset-Key"].ToString());
            Assert.Equal("X-Asset-Key", context.Response.Headers["Access-Control-Expose-Headers"].ToString());
        }
    }

    [Theory]
    [InlineData("Missing")]
    [InlineData("Foreign")]
    public async Task RunAsync_NoOwnedAsset_ReturnsSameNotFound(string key)
    {
        var token = TestContext.Current.CancellationToken;
        var owner = Guid.NewGuid();
        var context = HttpTestRequest.SignedIn(userId: owner);
        var other = Guid.NewGuid();
        _repository.Setup(r => r.FindAsync(other, AssetKey.Parse("Foreign"), token))
            .ReturnsAsync(new AssetContent([1], "image/png"));
        _repository.Setup(r => r.FindAsync(owner, AssetKey.Parse(key), token)).ReturnsAsync((AssetContent?)null);

        var result = await _function.RunAsync(context.Request, key, token);

        var error = Assert.IsType<ObjectResult>(result);
        Assert.Equal(404, error.StatusCode);
        Assert.Equal("asset_not_found", Assert.IsType<ProblemDetails>(error.Value).Extensions["code"]);
        Assert.False(context.Response.Headers.ContainsKey("X-Asset-Key"));
        Assert.Single(_repository.Invocations);
    }

    [Fact]
    public async Task RunAsync_InvalidKey_SkipsStorage()
    {
        var request = HttpTestRequest.SignedIn().Request;

        await Assert.ThrowsAsync<AssetInputException>(() =>
            _function.RunAsync(request, "../Logo", TestContext.Current.CancellationToken));
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RunAsync_NoCaller_RejectsBeforeStorage()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _function.RunAsync(new DefaultHttpContext().Request, "Logo", TestContext.Current.CancellationToken));
        _repository.VerifyNoOtherCalls();
    }
}
