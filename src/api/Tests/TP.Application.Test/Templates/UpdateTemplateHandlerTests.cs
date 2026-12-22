using Moq;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Templates;

public sealed class UpdateTemplateHandlerTests
{
    private readonly Mock<ITemplateRepository> _repository;
    private readonly UpdateTemplateHandler _handler;

    public UpdateTemplateHandlerTests()
    {
        _repository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        _handler = new UpdateTemplateHandler(new FindTemplateHandler(_repository.Object), _repository.Object);
    }

    [Fact]
    public async Task HandleAsync_MissingTemplate_RejectsWithoutWrite()
    {
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(store => store.FindAsync(userId, id, token)).ReturnsAsync((Template?)null);

        await Assert.ThrowsAsync<TemplateNotFoundException>(() =>
            _handler.HandleAsync(new UpdateTemplateCommand(userId, id, "Name", "<Border/>"), token));

        _repository.Verify(store => store.FindAsync(userId, id, token), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_ValidEdit_PreservesParametersAndVersion()
    {
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        const string text = "  <Border>\r\n exact text </Border>  ";
        var photo = TemplateParameter.Create("Photo", ParameterType.Image);
        var template = Template.Restore(userId, id, "Original", "<Grid />", [photo], "v1");
        _repository.Setup(store => store.FindAsync(userId, id, token)).ReturnsAsync(template);
        _repository.Setup(store => store.UpdateAsync(template, token)).Returns(Task.CompletedTask);

        await _handler.HandleAsync(new UpdateTemplateCommand(userId, id, "  Sales Invoice_2026_v2  ", text), token);

        _repository.Verify(store => store.UpdateAsync(template, token), Times.Once);
        Assert.Equal("Sales Invoice_2026_v2", template.Name);
        Assert.Equal(text, template.Axaml);
        Assert.Same(photo, Assert.Single(template.Parameters));
        Assert.Equal("v1", template.Version);
    }

    [Fact]
    public async Task HandleAsync_MaximumLengths_AcceptsUtf16Boundaries()
    {
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        var template = Template.Restore(userId, id, "Original", "<Grid />", [], "v1");
        _repository.Setup(store => store.FindAsync(userId, id, token)).ReturnsAsync(template);
        _repository.Setup(store => store.UpdateAsync(template, token)).Returns(Task.CompletedTask);
        var name = new string('n', 64);
        var text = string.Concat(Enumerable.Repeat("\U0001F642", 16_384));

        await _handler.HandleAsync(new UpdateTemplateCommand(userId, id, name, text), token);

        _repository.Verify(store => store.UpdateAsync(
            It.Is<Template>(item => item.Name == name && item.Axaml == text), token), Times.Once);
    }

    [Theory]
    [InlineData(null, "<Border/>", TemplateInputError.EmptyName)]
    [InlineData("  ", "<Border/>", TemplateInputError.EmptyName)]
    [InlineData("Event\u00a0invitation", "<Border/>", TemplateInputError.InvalidNameCharacters)]
    [InlineData("Name", null, TemplateInputError.EmptyTemplate)]
    [InlineData("Name", "  \r\n  ", TemplateInputError.EmptyTemplate)]
    public Task HandleAsync_InvalidFields_RejectsBeforeWrite(
        string? name, string? text, TemplateInputError expected) =>
        AssertRejectedAsync(name, text, expected);

    [Fact]
    public Task HandleAsync_LongName_RejectsAfterTrimming() =>
        AssertRejectedAsync($" {new string('n', 65)} ", "<Border/>", TemplateInputError.NameTooLong);

    [Fact]
    public Task HandleAsync_OversizedText_RejectsUtf16Length()
    {
        var text = string.Concat(Enumerable.Repeat("\U0001F642", 16_384)) + "x";

        return AssertRejectedAsync("Name", text, TemplateInputError.TemplateTooLarge);
    }

    private async Task AssertRejectedAsync(string? name, string? text, TemplateInputError expected)
    {
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        var template = Template.Restore(userId, id, "Original", "<Grid />", [], "v1");
        _repository.Setup(store => store.FindAsync(userId, id, token)).ReturnsAsync(template);

        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(new UpdateTemplateCommand(userId, id, name, text), token));

        Assert.Equal(expected, error.Error);
        _repository.Verify(store => store.FindAsync(userId, id, token), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleAsync_EmptyGuid_RejectsBeforeRepository(bool emptyUser)
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(
                new UpdateTemplateCommand(
                    emptyUser ? Guid.Empty : Guid.NewGuid(),
                    emptyUser ? Guid.NewGuid() : Guid.Empty,
                    "Name",
                    "<Border/>"),
                CancellationToken.None));

        Assert.Equal(emptyUser ? TemplateInputError.InvalidUserId : TemplateInputError.InvalidId,
            error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_CanceledRequest_DoesNotUpdate()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(
                new UpdateTemplateCommand(Guid.NewGuid(), Guid.NewGuid(), "Name", "<Border/>"),
                cancellation.Token));

        _repository.VerifyNoOtherCalls();
    }
}
