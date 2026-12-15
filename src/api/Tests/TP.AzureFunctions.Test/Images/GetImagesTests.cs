using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Images;
using TP.AzureFunctions.Images;
using Xunit;

namespace TP.AzureFunctions.Test.Images;

public sealed class GetImagesTests
{
    [Fact]
    public void RunAsync_Trigger_UsesGetImagesRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<GetImages>(nameof(GetImages.RunAsync), "get", "images");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunAsync_SignedInCaller_ReturnsOwnedImageSummaries(bool hasImages)
    {
        var owner = Guid.NewGuid();
        var image = new ImageSummary(Guid.NewGuid(), "test.png",
            new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero), "Test");
        var context = HttpTestRequest.SignedIn(userId: owner);
        var token = TestContext.Current.CancellationToken;
        var handler = new Mock<IListImagesHandler>(MockBehavior.Strict);
        handler.Setup(value => value.HandleAsync(owner, token))
            .ReturnsAsync(hasImages ? [image] : []);

        var result = await new GetImages(handler.Object).RunAsync(context.Request, token);

        handler.Verify(value => value.HandleAsync(owner, token), Times.Once);
        var response = JsonSerializer.SerializeToElement(
            Assert.IsType<OkObjectResult>(result).Value, JsonSerializerOptions.Web);
        var summary = new
        {
            id = image.Id,
            filename = image.Filename,
            createdUtc = image.CreatedUtc,
            templateName = image.TemplateName
        };
        var expected = JsonSerializer.SerializeToElement(new { items = hasImages ? new[] { summary } : [] });
        Assert.True(JsonElement.DeepEquals(expected, response), response.GetRawText());
    }
}
