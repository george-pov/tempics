using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Images;
using TP.AzureFunctions.Images;
using Xunit;

namespace TP.AzureFunctions.Test.Images;

public sealed class CreateImageTests
{
    [Fact]
    public async Task RunAsync_ValidRequest_ReturnsCreatedImage()
    {
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid());
        var body = JsonSerializer.Serialize(new { templateId = command.TemplateId });
        var context = HttpTestRequest.SignedIn(body, userId: command.UserId);
        var token = TestContext.Current.CancellationToken;
        var image = new ImageSummary(Guid.NewGuid(), "invitation.png",
            new DateTimeOffset(2026, 12, 4, 12, 30, 0, TimeSpan.Zero), "Event invitation");
        var handler = new Mock<ICreateImageHandler>(MockBehavior.Strict);
        handler.Setup(mock => mock.HandleAsync(command, token)).ReturnsAsync(image);

        var response = await new CreateImage(handler.Object).RunAsync(context.Request, token);

        var result = Assert.IsType<ObjectResult>(response);
        Assert.Equal(StatusCodes.Status201Created, result.StatusCode);
        Assert.Equal(new ImageSummaryResponse(image.Id, image.Filename, image.CreatedUtc, image.TemplateName),
            Assert.IsType<ImageSummaryResponse>(result.Value));
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
        handler.Verify(mock => mock.HandleAsync(command, token), Times.Once);
    }

    [Fact]
    public async Task RunAsync_NoHandler_ReturnsUnavailable()
    {
        var templateId = Guid.NewGuid();
        var body = JsonSerializer.Serialize(new { templateId });
        var request = HttpTestRequest.SignedIn(body).Request;
        var function = new CreateImage();

        var result = Assert.IsType<ObjectResult>(await function.RunAsync(request, CancellationToken.None));
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
    }
}
