using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Images;
using TP.AzureFunctions.Images;
using TP.Domain.Assets;
using TP.Domain.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Images;

public sealed class CreateImageTests
{
    private readonly Mock<ICreateImageHandler> _handler = new(MockBehavior.Strict);
    private readonly Guid _owner = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();
    private readonly ImageSummary _image = new(Guid.NewGuid(), "invitation.png",
        new DateTimeOffset(2026, 12, 4, 12, 30, 0, TimeSpan.Zero), "Event invitation");

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task RunAsync_ValidRequest_ReturnsCreatedImage(int valueCount)
    {
        var values = Enumerable.Range(0, valueCount)
            .Select(i => new ParameterValue(Guid.NewGuid(), $" {new string('x', 600)}{i} "))
            .ToArray();
        using var body = CreateBody();
        foreach (var value in values)
        {
            body.Add(new StringContent(value.Text!), value.ParameterId.ToString());
        }
        var token = TestContext.Current.CancellationToken;
        _handler.Setup(mock => mock.HandleAsync(It.Is<CreateImageCommand>(command =>
            command.UserId == _owner && command.TemplateId == _templateId &&
            command.Values.SequenceEqual(values)), token)).ReturnsAsync(_image);

        var response = await SendAsync(body);

        var result = Assert.IsType<ObjectResult>(response);
        Assert.Equal(StatusCodes.Status201Created, result.StatusCode);
        Assert.Equal(new ImageSummaryResponse(_image.Id, _image.Filename, _image.CreatedUtc, _image.TemplateName),
            Assert.IsType<ImageSummaryResponse>(result.Value));
    }

    [Fact]
    public async Task RunAsync_MixedValues_PreservesFilesByParameterId()
    {
        var logo = Guid.NewGuid();
        var banner = Guid.NewGuid();
        var guest = Guid.NewGuid();
        var bannerBytes = new byte[256 * 1024];
        bannerBytes[^1] = 3;
        using var body = CreateBody();
        body.Add(new ByteArrayContent([1, 2]), logo.ToString(), "same.png");
        body.Add(new StringContent(" Sam "), guest.ToString());
        body.Add(new ByteArrayContent(bannerBytes), banner.ToString(), "same.png");
        _handler.Setup(mock => mock.HandleAsync(It.IsAny<CreateImageCommand>(), TestContext.Current.CancellationToken))
            .ReturnsAsync(_image);

        await SendAsync(body);

        var command = Assert.IsType<CreateImageCommand>(Assert.Single(_handler.Invocations).Arguments[0]);
        Assert.Equal(_owner, command.UserId);
        Assert.Equal(_templateId, command.TemplateId);
        var values = command.Values.ToDictionary(item => item.ParameterId);
        Assert.Equal(" Sam ", values[guest].Text);
        Assert.Equal(new byte[] { 1, 2 }, values[logo].ImageBytes.ToArray());
        Assert.Equal(bannerBytes, values[banner].ImageBytes.ToArray());
    }

    [Fact]
    public async Task RunAsync_BlankText_RejectsRequest()
    {
        using var body = CreateBody();
        body.Add(new StringContent("  "), Guid.NewGuid().ToString());

        await Assert.ThrowsAsync<ParameterInputException>(() => SendAsync(body));
    }

    [Fact]
    public async Task RunAsync_DuplicateText_RejectsRequest()
    {
        using var body = CreateBody();
        var id = Guid.NewGuid().ToString();
        body.Add(new StringContent("Sam"), id);
        body.Add(new StringContent("Alex"), id);

        await Assert.ThrowsAsync<ImageInputException>(() => SendAsync(body));
    }

    [Theory]
    [InlineData("templateId")]
    [InlineData("ownerId")]
    [InlineData("not-a-guid")]
    public async Task RunAsync_InvalidField_RejectsRequest(string field)
    {
        using var body = CreateBody();
        body.Add(new StringContent(Guid.NewGuid().ToString()), field);
        await Assert.ThrowsAsync<ImageInputException>(() => SendAsync(body));
    }

    [Theory]
    [InlineData(0, AssetInputError.Invalid)]
    [InlineData(5 * 1024 * 1024 + 1, AssetInputError.TooLarge)]
    public async Task RunAsync_InvalidFileSize_RejectsRequest(int size, AssetInputError expected)
    {
        using var body = CreateBody();
        body.Add(new ByteArrayContent(new byte[size]), Guid.NewGuid().ToString(), "logo.png");
        var error = await Assert.ThrowsAsync<AssetInputException>(() => SendAsync(body));
        Assert.Equal(expected, error.Error);
    }

    [Fact]
    public async Task RunAsync_TooManyFiles_RejectsRequest()
    {
        using var body = CreateBody();
        for (var i = 0; i < 5; i++)
        {
            body.Add(new ByteArrayContent([1]), Guid.NewGuid().ToString(), "logo.png");
        }
        var error = await Assert.ThrowsAsync<AssetInputException>(() => SendAsync(body));
        Assert.Equal(AssetInputError.TooLarge, error.Error);
    }

    [Fact]
    public async Task RunAsync_OversizedText_RejectsRequest()
    {
        using var body = CreateBody();
        body.Add(new StringContent(new string('x', 128 * 1024 + 1)), Guid.NewGuid().ToString());
        var error = await Assert.ThrowsAsync<AssetInputException>(() => SendAsync(body));
        Assert.Equal(AssetInputError.TooLarge, error.Error);
    }

    private MultipartFormDataContent CreateBody() =>
        new() { { new StringContent(_templateId.ToString()), "templateId" } };

    private async Task<IActionResult> SendAsync(MultipartFormDataContent body)
    {
        var token = TestContext.Current.CancellationToken;
        var request = HttpTestRequest.SignedIn(userId: _owner).Request;
        request.ContentType = body.Headers.ContentType?.ToString();
        request.Body = await body.ReadAsStreamAsync(token);
        return await new CreateImage(_handler.Object).RunAsync(request, token);
    }
}
