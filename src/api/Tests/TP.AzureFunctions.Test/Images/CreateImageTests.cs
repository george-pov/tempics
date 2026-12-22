using System.Text.Json;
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
            .Select(i => new ParameterValue($"Guest{i}", $" {new string('x', 600)}{i} "))
            .ToArray();
        using var body = CreateBody();
        if (values.Length > 0)
        {
            var text = values.ToDictionary(value => value.Name, value => value.Text);
            body.Add(new StringContent(JsonSerializer.Serialize(text)), "text");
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
    public async Task RunAsync_MixedValues_PreservesFilesByName()
    {
        var bannerBytes = new byte[256 * 1024];
        bannerBytes[^1] = 3;
        using var body = CreateBody();
        body.Add(new ByteArrayContent([1, 2]), "Photo", "same.png");
        body.Add(new StringContent("""{"Guest":" Sam ","guest":"Jo","templateId":"Event"}"""), "text");
        body.Add(new ByteArrayContent(bannerBytes), "photo", "same.png");
        _handler.Setup(mock => mock.HandleAsync(It.IsAny<CreateImageCommand>(), TestContext.Current.CancellationToken))
            .ReturnsAsync(_image);

        await SendAsync(body);

        var command = Assert.IsType<CreateImageCommand>(Assert.Single(_handler.Invocations).Arguments[0]);
        Assert.Equal(_owner, command.UserId);
        Assert.Equal(_templateId, command.TemplateId);
        var values = command.Values.ToDictionary(item => item.Name);
        Assert.Equal(" Sam ", values["Guest"].Text);
        Assert.Equal("Jo", values["guest"].Text);
        Assert.Equal("Event", values["templateId"].Text);
        Assert.Equal(new byte[] { 1, 2 }, values["Photo"].ImageBytes.ToArray());
        Assert.Equal(bannerBytes, values["photo"].ImageBytes.ToArray());
    }

    [Theory]
    [InlineData("templateId")]
    [InlineData("text")]
    public async Task RunAsync_FileNamedLikeFormField_PreservesBoth(string name)
    {
        using var body = CreateBody();
        body.Add(new StringContent("""{"Guest":"Sam"}"""), "text");
        body.Add(new ByteArrayContent([1]), name, "photo.png");
        _handler.Setup(mock => mock.HandleAsync(It.IsAny<CreateImageCommand>(), TestContext.Current.CancellationToken))
            .ReturnsAsync(_image);

        await SendAsync(body);

        var command = Assert.IsType<CreateImageCommand>(Assert.Single(_handler.Invocations).Arguments[0]);
        Assert.Equal(_templateId, command.TemplateId);
        Assert.Equal("Sam", Assert.Single(command.Values, item => item.Name == "Guest").Text);
        Assert.Equal(new byte[] { 1 }, Assert.Single(command.Values, item => item.Name == name).ImageBytes.ToArray());
    }

    [Fact]
    public async Task RunAsync_BlankText_RejectsRequest()
    {
        using var body = CreateBody();
        body.Add(new StringContent("""{"Guest":"  "}"""), "text");

        await Assert.ThrowsAsync<ParameterInputException>(() => SendAsync(body));
    }

    [Theory]
    [InlineData("""{"Guest":"Sam","Guest":"Alex"}""")]
    [InlineData("""{"Guest":42}""")]
    [InlineData("null")]
    [InlineData("invalid")]
    public async Task RunAsync_InvalidText_RejectsRequest(string text)
    {
        using var body = CreateBody();
        body.Add(new StringContent(text), "text");

        await Assert.ThrowsAsync<ImageInputException>(() => SendAsync(body));
    }

    [Theory]
    [InlineData("templateId")]
    [InlineData("ownerId")]
    [InlineData("Guest")]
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
        body.Add(new ByteArrayContent(new byte[size]), "Logo", "logo.png");
        var error = await Assert.ThrowsAsync<AssetInputException>(() => SendAsync(body));
        Assert.Equal(expected, error.Error);
    }

    [Fact]
    public async Task RunAsync_TooManyFiles_RejectsRequest()
    {
        using var body = CreateBody();
        for (var i = 0; i < 5; i++)
        {
            body.Add(new ByteArrayContent([1]), $"Logo{i}", "logo.png");
        }
        var error = await Assert.ThrowsAsync<AssetInputException>(() => SendAsync(body));
        Assert.Equal(AssetInputError.TooLarge, error.Error);
    }

    [Fact]
    public async Task RunAsync_OversizedText_RejectsRequest()
    {
        using var body = CreateBody();
        body.Add(new StringContent(new string('x', 128 * 1024 + 1)), "text");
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
