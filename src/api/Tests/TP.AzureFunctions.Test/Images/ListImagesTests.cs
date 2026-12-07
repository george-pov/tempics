using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Images;
using TP.AzureFunctions.Images;
using Xunit;

namespace TP.AzureFunctions.Test.Images;

public sealed class ListImagesTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunAsync_SignedInCaller_ReturnsOwnedImageSummaries(bool hasImages)
    {
        var owner = Guid.NewGuid();
        var image = new ImageSummary(Guid.NewGuid(), "test.png",
            new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero), "Test");
        var context = HttpTestRequest.SignedIn(userId: owner);
        using var cancellation = new CancellationTokenSource();
        var repository = new Mock<IImageRepository>(MockBehavior.Strict);
        repository.Setup(store => store.ListAsync(owner, cancellation.Token))
            .ReturnsAsync(hasImages ? [image] : []);

        var result = await new ListImages(repository.Object).RunAsync(context.Request, cancellation.Token);

        repository.Verify(store => store.ListAsync(owner, cancellation.Token), Times.Once);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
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
