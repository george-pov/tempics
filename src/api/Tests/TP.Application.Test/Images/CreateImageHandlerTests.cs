using System.Text;
using Moq;
using TP.Application.Images;
using TP.Application.Rendering;
using TP.Application.Storage;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Images;

public sealed class CreateImageHandlerTests
{
    private readonly Mock<ITemplateRepository> _templates;
    private readonly Mock<IAxamlRenderer> _renderer;
    private readonly Mock<IImageRepository> _images;
    private readonly Mock<IBlobStore> _blobStore;
    private readonly Mock<TimeProvider> _time;
    private readonly CreateImageHandler _handler;

    public CreateImageHandlerTests()
    {
        _templates = new Mock<ITemplateRepository>(MockBehavior.Strict);
        _renderer = new Mock<IAxamlRenderer>(MockBehavior.Strict);
        _images = new Mock<IImageRepository>(MockBehavior.Strict);
        _blobStore = new Mock<IBlobStore>(MockBehavior.Strict);
        _time = new Mock<TimeProvider>(MockBehavior.Strict);

        _handler = new CreateImageHandler(
            new FindTemplateHandler(_templates.Object), _renderer.Object, _images.Object, _time.Object, _blobStore.Object);
    }

    [Fact]
    public async Task HandleAsync_MissingTemplate_DoesNotRenderOrSave()
    {
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid());
        _templates.Setup(store => store.FindAsync(command.UserId, command.TemplateId, CancellationToken.None))
            .ReturnsAsync((ImageTemplate?)null);

        await Assert.ThrowsAsync<TemplateNotFoundException>(() => _handler.HandleAsync(command, CancellationToken.None));

        _renderer.VerifyNoOtherCalls();
        _images.VerifyNoOtherCalls();
        _blobStore.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Event invitation", "Event-invitation")]
    [InlineData("Event invitation!", "Event-invitation!")]
    [InlineData("-Event invitation_v2-", "-Event-invitation_v2-")]
    public async Task HandleAsync_OwnedTemplate_UploadsPngAndSavesMetadata(string name, string prefix)
    {
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid());
        var template = ImageTemplate.Restore(command.UserId, command.TemplateId, name, "<Border />");
        var createdUtc = new DateTimeOffset(2026, 12, 4, 12, 30, 0, TimeSpan.Zero);
        byte[] png = [1, 2, 3];
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;

        _templates.Setup(store => store.FindAsync(command.UserId, command.TemplateId, token))
            .ReturnsAsync(template);
        _renderer.Setup(value => value.RenderAsync(
                It.Is<ReadOnlyMemory<byte>>(axaml => Encoding.UTF8.GetString(axaml.ToArray()) == template.Template),
                token))
            .ReturnsAsync(new RenderImageResult(png));
        _blobStore.Setup(store => store.UploadAsync(
                It.IsAny<string>(), It.IsAny<ReadOnlyMemory<byte>>(), ImageContentTypes.Png, token))
            .Returns(Task.CompletedTask);
        _images.Setup(store => store.CreateAsync(command.UserId, It.IsAny<ImageSummary>(), It.IsAny<string>(), token))
            .Returns(Task.CompletedTask);
        _time.Setup(provider => provider.GetUtcNow()).Returns(createdUtc);

        var result = await _handler.HandleAsync(command, token);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(template.Name, result.TemplateName);
        Assert.Equal(createdUtc, result.CreatedUtc);
        Assert.Equal($"{prefix}-{result.Id:D}-20261204T123000000Z.png", result.Filename);
        var blobName = $"{command.UserId:D}/{result.Id:D}.png";
        _blobStore.Verify(store => store.UploadAsync(blobName,
            It.Is<ReadOnlyMemory<byte>>(content => content.ToArray().SequenceEqual(png)),
            ImageContentTypes.Png, token), Times.Once);
        _images.Verify(store => store.CreateAsync(command.UserId, result, blobName, token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_MetadataWriteFails_PropagatesFailure()
    {
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid());
        var template = ImageTemplate.Restore(command.UserId, command.TemplateId, "Event", "<Border />");
        var token = TestContext.Current.CancellationToken;
        var failure = new IOException();

        _templates.Setup(store => store.FindAsync(command.UserId, command.TemplateId, token))
            .ReturnsAsync(template);
        _renderer.Setup(renderer => renderer.RenderAsync(It.IsAny<ReadOnlyMemory<byte>>(), token))
            .ReturnsAsync(new RenderImageResult(new byte[] { 1 }));
        _time.Setup(provider => provider.GetUtcNow()).Returns(DateTimeOffset.UnixEpoch);
        _blobStore.Setup(store => store.UploadAsync(
                It.IsAny<string>(), It.IsAny<ReadOnlyMemory<byte>>(), ImageContentTypes.Png, token))
            .Returns(Task.CompletedTask);
        _images.Setup(store => store.CreateAsync(command.UserId, It.IsAny<ImageSummary>(), It.IsAny<string>(), token))
            .ThrowsAsync(failure);

        var actual = await Assert.ThrowsAsync<IOException>(() => _handler.HandleAsync(command, token));

        Assert.Same(failure, actual);
    }
}
