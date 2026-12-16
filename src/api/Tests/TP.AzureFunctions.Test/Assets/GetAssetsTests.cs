using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Assets;
using TP.AzureFunctions.Assets;
using Xunit;

namespace TP.AzureFunctions.Test.Assets;

public sealed class GetAssetsTests
{
    [Fact]
    public void RunAsync_Trigger_UsesGetAssetsRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<GetAssets>(nameof(GetAssets.RunAsync), "get", "assets");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunAsync_SignedInCaller_ReturnsOnlyOwnedSummaries(bool hasAssets)
    {
        var owner = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        var request = HttpTestRequest.SignedIn(userId: owner).Request;
        var repository = new Mock<IAssetRepository>(MockBehavior.Strict);
        repository.Setup(store => store.ListAsync(owner, token))
            .ReturnsAsync(hasAssets ? [new AssetSummary("Logo", 100, 80)] : []);
        var function = new GetAssets(new ListAssetsHandler(repository.Object));

        var result = Assert.IsType<OkObjectResult>(await function.RunAsync(request, token));

        var response = JsonSerializer.SerializeToElement(result.Value, JsonSerializerOptions.Web);
        var asset = new { key = "Logo", width = 100, height = 80 };
        var expected = JsonSerializer.SerializeToElement(new { items = hasAssets ? new[] { asset } : [] });
        Assert.True(JsonElement.DeepEquals(expected, response));
    }
}
