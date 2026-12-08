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
        _handler = new UpdateTemplateHandler(_repository.Object);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleAsync_RepositoryResult_ReturnsResult(bool exists)
    {
        _repository.Setup(store => store.UpdateAsync(It.IsAny<ImageTemplate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(exists);

        var result = await _handler.HandleAsync(
            new UpdateTemplateCommand(Guid.NewGuid(), Guid.NewGuid(), "Name", "<Border/>"),
            CancellationToken.None);

        Assert.Equal(exists, result);
    }

    [Fact]
    public async Task HandleAsync_ValidReplacement_ForwardsOwnedFieldsAndCancellation()
    {
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        const string text = "  <Border>\r\n exact text </Border>  ";
        _repository.Setup(store => store.UpdateAsync(It.IsAny<ImageTemplate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        using var cancellation = new CancellationTokenSource();

        await _handler.HandleAsync(
            new UpdateTemplateCommand(userId, id, "  Sales Invoice_2026-v2  ", text),
            cancellation.Token);

        _repository.Verify(store => store.UpdateAsync(
            ImageTemplate.Restore(userId, id, "Sales Invoice_2026-v2", text), cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_MaximumLengths_AcceptsUtf16Boundaries()
    {
        _repository.Setup(store => store.UpdateAsync(It.IsAny<ImageTemplate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var name = new string('n', 100);
        var text = string.Concat(Enumerable.Repeat("\U0001F642", 8_192));

        var result = await _handler.HandleAsync(
            new UpdateTemplateCommand(Guid.NewGuid(), Guid.NewGuid(), name, text),
            CancellationToken.None);

        Assert.True(result);
        _repository.Verify(store => store.UpdateAsync(
            It.Is<ImageTemplate>(template => template.Name == name && template.Template == text),
            CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData(null, "<Border/>", TemplateInputError.EmptyName)]
    [InlineData("  ", "<Border/>", TemplateInputError.EmptyName)]
    [InlineData("Event\u00a0invitation", "<Border/>", TemplateInputError.InvalidNameCharacters)]
    [InlineData("Name", null, TemplateInputError.EmptyTemplate)]
    [InlineData("Name", "  \r\n  ", TemplateInputError.EmptyTemplate)]
    public async Task HandleAsync_EmptyFields_RejectsBeforeRepository(
        string? name,
        string? text,
        TemplateInputError expected)
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(
                new UpdateTemplateCommand(Guid.NewGuid(), Guid.NewGuid(), name, text),
                CancellationToken.None));

        Assert.Equal(expected, error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_LongName_RejectsAfterTrimming()
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(
                new UpdateTemplateCommand(
                    Guid.NewGuid(), Guid.NewGuid(), $" {new string('n', 101)} ", "<Border/>"),
                CancellationToken.None));

        Assert.Equal(TemplateInputError.NameTooLong, error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_OversizedText_RejectsUtf16Length()
    {
        var text = string.Concat(Enumerable.Repeat("\U0001F642", 8_193));

        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(
                new UpdateTemplateCommand(Guid.NewGuid(), Guid.NewGuid(), "Name", text),
                CancellationToken.None));

        Assert.Equal(TemplateInputError.TemplateTooLarge, error.Error);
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
