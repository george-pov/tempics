using Moq;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Templates;

public sealed class CreateTemplateHandlerTests
{
    private readonly Mock<ITemplateRepository> _repository;
    private readonly CreateTemplateHandler _handler;

    public CreateTemplateHandlerTests()
    {
        _repository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        _handler = new CreateTemplateHandler(_repository.Object);
    }

    [Fact]
    public async Task HandleAsync_ValidInput_InsertsOwnedTemplateWithExactText()
    {
        var userId = Guid.NewGuid();
        const string text = "  <Border>\r\n  text  \r\n</Border>  ";
        _repository.Setup(store => store.CreateAsync(It.IsAny<Template>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _handler.HandleAsync(
            new CreateTemplateCommand(userId, "  Sales Invoice_2026_v2  ", text),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Sales Invoice_2026_v2", result.Name);
        _repository.Verify(store => store.CreateAsync(
            It.Is<Template>(template => template.UserId == userId && template.Id == result.Id &&
                template.Name == "Sales Invoice_2026_v2" && template.Axaml == text),
            CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_ValidInput_PassesCancellationToRepository()
    {
        _repository.Setup(store => store.CreateAsync(It.IsAny<Template>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        using var cancellation = new CancellationTokenSource();

        await _handler.HandleAsync(
            new CreateTemplateCommand(Guid.NewGuid(), "Name", "<Border/>"),
            cancellation.Token);

        _repository.Verify(store => store.CreateAsync(It.IsAny<Template>(), cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_MaximumLengths_AcceptsInput()
    {
        _repository.Setup(store => store.CreateAsync(It.IsAny<Template>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var name = new string('n', 64);
        var text = new string('x', 32_768);

        var result = await _handler.HandleAsync(
            new CreateTemplateCommand(Guid.NewGuid(), name, text),
            CancellationToken.None);

        Assert.Equal(name, result.Name);
        _repository.Verify(store => store.CreateAsync(
            It.Is<Template>(template => template.Axaml == text), CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData(null, "<Border/>", TemplateInputError.EmptyName)]
    [InlineData("  ", "<Border/>", TemplateInputError.EmptyName)]
    [InlineData("Event\tinvitation", "<Border/>", TemplateInputError.InvalidNameCharacters)]
    [InlineData("Caf\u00e9", "<Border/>", TemplateInputError.InvalidNameCharacters)]
    [InlineData("event.png", "<Border/>", TemplateInputError.InvalidNameCharacters)]
    [InlineData("Event-invitation", "<Border/>", TemplateInputError.InvalidNameCharacters)]
    [InlineData("1Event", "<Border/>", TemplateInputError.InvalidNameCharacters)]
    [InlineData("Name", null, TemplateInputError.EmptyTemplate)]
    [InlineData("Name", "  \r\n  ", TemplateInputError.EmptyTemplate)]
    public async Task HandleAsync_InvalidFields_RejectsWithoutPersistence(
        string? name,
        string? text,
        TemplateInputError expectedError)
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(
                new CreateTemplateCommand(Guid.NewGuid(), name, text),
                CancellationToken.None));

        Assert.Equal(expectedError, error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_LongName_RejectsAfterTrimming()
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(
                new CreateTemplateCommand(Guid.NewGuid(), $" {new string('n', 65)} ", "<Border/>"),
                CancellationToken.None));

        Assert.Equal(TemplateInputError.NameTooLong, error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_OversizedTemplate_RejectsUtf16Length()
    {
        var text = string.Concat(Enumerable.Repeat("\U0001F642", 16_384)) + "x";

        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(
                new CreateTemplateCommand(Guid.NewGuid(), "Name", text),
                CancellationToken.None));

        Assert.Equal(TemplateInputError.TemplateTooLarge, error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_EmptyUserId_RejectsWithoutPersistence()
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(
                new CreateTemplateCommand(Guid.Empty, "Name", "<Border/>"),
                CancellationToken.None));

        Assert.Equal(TemplateInputError.InvalidUserId, error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_CanceledRequest_DoesNotPersist()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(
                new CreateTemplateCommand(Guid.NewGuid(), "Name", "<Border/>"),
                cancellation.Token));

        _repository.VerifyNoOtherCalls();
    }
}
