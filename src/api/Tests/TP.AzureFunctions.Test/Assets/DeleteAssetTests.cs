using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Assets;
using TP.AzureFunctions.Assets;
using TP.Domain.Assets;
using Xunit;

namespace TP.AzureFunctions.Test.Assets;

public sealed class DeleteAssetTests
{
    private readonly Mock<IAssetRepository> _repository = new(MockBehavior.Strict);
    private readonly DeleteAsset _function;

    public DeleteAssetTests()
    {
        _function = new DeleteAsset(new DeleteAssetHandler(_repository.Object));
    }

    [Fact]
    public void RunAsync_Trigger_UsesAssetRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<DeleteAsset>(nameof(DeleteAsset.RunAsync), "delete", "assets/{key}");

    [Fact]
    public async Task RunAsync_OwnedAsset_ReturnsNoContent()
    {
        var token = TestContext.Current.CancellationToken;
        var owner = Guid.NewGuid();
        var request = HttpTestRequest.SignedIn(userId: owner).Request;
        var key = AssetKey.Parse("Logo");
        _repository.Setup(r => r.DeleteAsync(owner, key, token)).ReturnsAsync(true);

        var result = await _function.RunAsync(request, "Logo", token);

        Assert.IsType<NoContentResult>(result);
        _repository.Verify(r => r.DeleteAsync(owner, key, token), Times.Once);
    }

    [Fact]
    public async Task RunAsync_NoOwnedAsset_ReturnsNotFound()
    {
        var token = TestContext.Current.CancellationToken;
        var owner = Guid.NewGuid();
        var request = HttpTestRequest.SignedIn(userId: owner).Request;
        _repository.Setup(r => r.DeleteAsync(owner, AssetKey.Parse("Logo"), token)).ReturnsAsync(false);

        var result = await _function.RunAsync(request, "Logo", token);

        var error = Assert.IsType<ObjectResult>(result);
        Assert.Equal(404, error.StatusCode);
        Assert.Equal("asset_not_found", Assert.IsType<ProblemDetails>(error.Value).Extensions["code"]);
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
    public async Task RunAsync_NoCaller_SkipsStorage()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _function.RunAsync(new DefaultHttpContext().Request, "Logo", TestContext.Current.CancellationToken));
        _repository.VerifyNoOtherCalls();
    }
}
