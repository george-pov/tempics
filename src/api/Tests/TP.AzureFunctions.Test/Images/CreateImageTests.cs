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
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(2)]
    public async Task RunAsync_ValidRequest_ReturnsCreatedImage(int? valueCount)
    {
        var userId = Guid.NewGuid();
        var templateId = Guid.NewGuid();
        var values = Enumerable.Range(0, valueCount ?? 0)
            .Select(i => new { parameterId = Guid.NewGuid(), value = $" {new string('x', 600)}{i} " })
            .ToArray();
        var body = valueCount is null
            ? JsonSerializer.Serialize(new { templateId })
            : JsonSerializer.Serialize(new { templateId, values });
        var context = HttpTestRequest.SignedIn(body, userId: userId);
        var token = TestContext.Current.CancellationToken;
        var image = new ImageSummary(Guid.NewGuid(), "invitation.png",
            new DateTimeOffset(2026, 12, 4, 12, 30, 0, TimeSpan.Zero), "Event invitation");
        var handler = new Mock<ICreateImageHandler>(MockBehavior.Strict);
        handler.Setup(mock => mock.HandleAsync(It.IsAny<CreateImageCommand>(), token)).ReturnsAsync(image);

        var response = await new CreateImage(handler.Object).RunAsync(context.Request, token);

        var result = Assert.IsType<ObjectResult>(response);
        Assert.Equal(StatusCodes.Status201Created, result.StatusCode);
        Assert.Equal(new ImageSummaryResponse(image.Id, image.Filename, image.CreatedUtc, image.TemplateName),
            Assert.IsType<ImageSummaryResponse>(result.Value));
        var expected = values.Select(item => new ParameterValue(item.parameterId, item.value));
        handler.Verify(mock => mock.HandleAsync(It.Is<CreateImageCommand>(command =>
            command.UserId == userId && command.TemplateId == templateId &&
            command.Values.SequenceEqual(expected)), token), Times.Once);
    }

    [Fact]
    public async Task RunAsync_NullEntry_ReturnsBadRequest()
    {
        var body = JsonSerializer.Serialize(new { templateId = Guid.NewGuid(), values = new object?[] { null } });
        var request = HttpTestRequest.SignedIn(body).Request;

        var response = await new CreateImage().RunAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(response).StatusCode);
    }

    [Fact]
    public async Task RunAsync_OversizedBody_ReturnsTooLarge()
    {
        var request = HttpTestRequest.SignedIn(new string('x', 128 * 1024 + 1)).Request;

        var response = await new CreateImage().RunAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, Assert.IsType<ObjectResult>(response).StatusCode);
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
