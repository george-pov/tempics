using System.Text;
using Moq;
using TP.Application.Assets;
using TP.Application.Images;
using TP.Application.Parameters;
using TP.Application.Rendering;
using TP.Application.Storage;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Images;

public sealed class CreateImageHandlerTests
{
    private readonly Mock<ITemplateRepository> _templates;
    private readonly Mock<IParameterRepository> _parameters;
    private readonly Mock<IAssetRepository> _assets = new(MockBehavior.Strict);
    private readonly Mock<IAxamlRenderer> _renderer;
    private readonly Mock<IImageRepository> _images;
    private readonly Mock<IBlobStore> _blobStore;
    private readonly Mock<TimeProvider> _time;
    private readonly CreateImageHandler _handler;

    public CreateImageHandlerTests()
    {
        _templates = new Mock<ITemplateRepository>(MockBehavior.Strict);
        _parameters = new Mock<IParameterRepository>(MockBehavior.Strict);
        _renderer = new Mock<IAxamlRenderer>(MockBehavior.Strict);
        _images = new Mock<IImageRepository>(MockBehavior.Strict);
        _blobStore = new Mock<IBlobStore>(MockBehavior.Strict);
        _time = new Mock<TimeProvider>(MockBehavior.Strict);

        _handler = new CreateImageHandler(
            new FindTemplateHandler(_templates.Object), _parameters.Object, new AssetResolver(_assets.Object), _renderer.Object,
            _images.Object, _time.Object, _blobStore.Object);
    }

    [Fact]
    public async Task HandleAsync_AssetAndText_ResolvesOriginalKeyAndRendersExpandedText()
    {
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest");
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid(), [new(guest.Id, "Sam")]);
        const string markup = """
            <Grid xmlns="https://github.com/avaloniaui">
              <Image Source="{DynamicResource Asset_Logo}" />
              <TextBlock Text="[[Guest]]" />
            </Grid>
            """;
        byte[] logo = [1, 2, 3];
        _assets.Setup(store => store.FindAsync(command.UserId, "Logo", TestContext.Current.CancellationToken))
            .ReturnsAsync(new AssetContent(logo, "image/png"));

        await AssertRenderAsync(command, [guest], markup, markup.Replace("[[Guest]]", "Sam"), logo);
    }

    [Fact]
    public async Task HandleAsync_MissingAsset_DoesNotRenderOrSave()
    {
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid(), []);
        var token = TestContext.Current.CancellationToken;
        SetupTemplate(command, [], """
            <Image xmlns="https://github.com/avaloniaui" Source="{DynamicResource Asset_Logo}" />
            """);
        _assets.Setup(store => store.FindAsync(command.UserId, "Logo", token)).ReturnsAsync((AssetContent?)null);

        await Assert.ThrowsAsync<AssetReferenceException>(() => _handler.HandleAsync(command, token));

        _renderer.VerifyNoOtherCalls();
        _images.VerifyNoOtherCalls();
        _blobStore.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_ParameterizedSource_RejectsBeforeAssetRead()
    {
        var name = TemplateParameter.Create(Guid.NewGuid(), "Name");
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid(), [new(name.Id, "Logo")]);
        SetupTemplate(command, [name], """
            <Image xmlns="https://github.com/avaloniaui" Source="{DynamicResource Asset_[[Name]]}" />
            """);

        await Assert.ThrowsAsync<AssetReferenceException>(() =>
            _handler.HandleAsync(command, TestContext.Current.CancellationToken));

        _assets.VerifyNoOtherCalls();
        _renderer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_MissingTemplate_DoesNotRenderOrSave()
    {
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid(), []);
        _templates.Setup(store => store.FindAsync(command.UserId, command.TemplateId, CancellationToken.None))
            .ReturnsAsync((Template?)null);

        await Assert.ThrowsAsync<TemplateNotFoundException>(() => _handler.HandleAsync(command, CancellationToken.None));

        _parameters.VerifyNoOtherCalls();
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
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid(), []);
        var template = Template.Restore(command.UserId, command.TemplateId, name, "<TextBlock Text=\"[[Guest]]\" />");
        var createdUtc = new DateTimeOffset(2026, 12, 4, 12, 30, 0, TimeSpan.Zero);
        byte[] png = [1, 2, 3];
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;

        _templates.Setup(store => store.FindAsync(command.UserId, command.TemplateId, token))
            .ReturnsAsync(template);
        _parameters.Setup(store => store.ListAsync(command.UserId, command.TemplateId, token))
            .ReturnsAsync([]);
        _renderer.Setup(value => value.RenderAsync(
                It.Is<ReadOnlyMemory<byte>>(axaml => Encoding.UTF8.GetString(axaml.ToArray()) == template.Axaml),
                It.Is<IReadOnlyDictionary<string, byte[]>>(assets => assets.Count == 0),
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
    public async Task HandleAsync_Values_OnlyReplacesMatchingOriginalTokens()
    {
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest");
        var greeting = TemplateParameter.Create(Guid.NewGuid(), "Greeting");
        var unused = TemplateParameter.Create(Guid.NewGuid(), "Unused");
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid(),
            [new(greeting.Id, "Hi [[Guest]]"), new(unused.Id, "ignored"), new(guest.Id, " Sam & \"Jo\" <3 ")]);
        const string markup = """<TextBlock Text="[[Greeting]]:[[Guest]][[Guest]][[guest]][[Missing]]" />""";
        const string escaped = " Sam &amp; &quot;Jo&quot; &lt;3 ";
        const string expected = $"""<TextBlock Text="Hi [[Guest]]:{escaped}{escaped}[[guest]][[Missing]]" />""";

        await AssertRenderAsync(command, [guest, greeting, unused], markup, expected);
    }

    [Theory]
    [InlineData("""<TextBlock Text="[[Guest]]" />""", """<TextBlock Text="{}{Binding Name}" />""")]
    [InlineData("<TextBlock Text='[[Guest]]' />", "<TextBlock Text='{}{Binding Name}' />")]
    [InlineData("<TextBlock Text='Hello [[Guest]]' />", "<TextBlock Text='Hello {Binding Name}' />")]
    [InlineData("<TextBlock>Hello</TextBlock>", "<TextBlock>Hello</TextBlock>")]
    public async Task HandleAsync_OptionalMatch_RendersLiteralText(string markup, string expected)
    {
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest");
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid(), [new(guest.Id, "{Binding Name}")]);

        await AssertRenderAsync(command, [guest], markup, expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \t")]
    public async Task HandleAsync_BlankValue_RejectsUnusedParameter(string? value)
    {
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest");
        await AssertInvalidAsync([guest], [new(guest.Id, value!)]);
    }

    [Fact]
    public async Task HandleAsync_MissingValue_DoesNotRenderOrSave()
    {
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest");
        await AssertInvalidAsync([guest], []);
    }

    [Fact]
    public async Task HandleAsync_DuplicateId_CannotReplaceMissingValue()
    {
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest");
        var greeting = TemplateParameter.Create(Guid.NewGuid(), "Greeting");
        await AssertInvalidAsync([guest, greeting], [new(guest.Id, "Sam"), new(guest.Id, "Joe")]);
    }

    [Fact]
    public async Task HandleAsync_UnknownId_DoesNotRenderOrSave()
    {
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest");
        await AssertInvalidAsync([guest], [new(Guid.NewGuid(), "Sam")]);
    }

    [Fact]
    public async Task HandleAsync_ExcessiveExpansion_DoesNotRenderOrSave()
    {
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest");
        var markup = string.Concat(Enumerable.Repeat("[[Guest]]", 1025));
        await AssertInvalidAsync([guest], [new(guest.Id, new string('x', 1024))], markup);
    }

    [Fact]
    public async Task HandleAsync_MetadataWriteFails_PropagatesFailure()
    {
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid(), []);
        var template = Template.Restore(command.UserId, command.TemplateId, "Event", "<Border />");
        var token = TestContext.Current.CancellationToken;
        var failure = new IOException();

        _templates.Setup(store => store.FindAsync(command.UserId, command.TemplateId, token))
            .ReturnsAsync(template);
        _parameters.Setup(store => store.ListAsync(command.UserId, command.TemplateId, token))
            .ReturnsAsync([]);
        _renderer.Setup(renderer => renderer.RenderAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.Is<IReadOnlyDictionary<string, byte[]>>(assets => assets.Count == 0),
            token))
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

    private async Task AssertRenderAsync(CreateImageCommand command,
        IReadOnlyList<TemplateParameter> definitions, string markup, string expected, byte[]? logo = null)
    {
        var token = TestContext.Current.CancellationToken;
        SetupTemplate(command, definitions, markup);
        _renderer.Setup(renderer => renderer.RenderAsync(
                It.Is<ReadOnlyMemory<byte>>(bytes => Encoding.UTF8.GetString(bytes.ToArray()) == expected),
                It.Is<IReadOnlyDictionary<string, byte[]>>(assets =>
                    logo == null ? assets.Count == 0 : assets.Count == 1 && assets["Logo"] == logo), token))
            .ReturnsAsync(new RenderImageResult(new byte[] { 1 }));
        _time.Setup(provider => provider.GetUtcNow()).Returns(DateTimeOffset.UnixEpoch);
        _blobStore.Setup(store => store.UploadAsync(
                It.IsAny<string>(), It.IsAny<ReadOnlyMemory<byte>>(), ImageContentTypes.Png, token))
            .Returns(Task.CompletedTask);
        _images.Setup(store => store.CreateAsync(command.UserId, It.IsAny<ImageSummary>(), It.IsAny<string>(), token))
            .Returns(Task.CompletedTask);

        await _handler.HandleAsync(command, token);
        _renderer.Verify(renderer => renderer.RenderAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<IReadOnlyDictionary<string, byte[]>>(), token), Times.Once);
    }

    private async Task AssertInvalidAsync(IReadOnlyList<TemplateParameter> definitions,
        IReadOnlyList<ParameterValue> values, string markup = "<Border />")
    {
        var command = new CreateImageCommand(Guid.NewGuid(), Guid.NewGuid(), values);
        SetupTemplate(command, definitions, markup);

        await Assert.ThrowsAsync<ImageInputException>(() =>
            _handler.HandleAsync(command, TestContext.Current.CancellationToken));

        _renderer.VerifyNoOtherCalls();
        _blobStore.VerifyNoOtherCalls();
        _images.VerifyNoOtherCalls();
    }

    private void SetupTemplate(CreateImageCommand command, IReadOnlyList<TemplateParameter> definitions, string markup)
    {
        var token = TestContext.Current.CancellationToken;
        _templates.Setup(store => store.FindAsync(command.UserId, command.TemplateId, token))
            .ReturnsAsync(Template.Restore(command.UserId, command.TemplateId, "Event", markup));
        _parameters.Setup(store => store.ListAsync(command.UserId, command.TemplateId, token))
            .ReturnsAsync(definitions);
    }
}
