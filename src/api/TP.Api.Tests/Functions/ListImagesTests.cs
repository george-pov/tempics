using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TP.Application.Images;
using TP.AzureFunctions.Images;
using Xunit;

namespace TP.Api.Tests.Functions;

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
        var repository = new ImageRepository(hasImages ? [image] : []);
        var context = TemplateFunctionFixture.Http(owner);
        using var cancellation = new CancellationTokenSource();

        var result = await new ListImages(repository).RunAsync(context.Request, cancellation.Token);

        Assert.Equal((owner, cancellation.Token), repository.Request);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
        var response = ResponseJson.ToElement(Assert.IsType<OkObjectResult>(result).Value);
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

    private sealed class ImageRepository(IReadOnlyList<ImageSummary> images) : IImageRepository
    {
        public (Guid Owner, CancellationToken Token) Request { get; private set; }

        public Task<IReadOnlyList<ImageSummary>> ListAsync(
            Guid userId, CancellationToken cancellationToken)
        {
            Request = (userId, cancellationToken);
            return Task.FromResult(images);
        }
    }
}
