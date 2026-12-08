using Moq;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Templates;

public sealed class FindTemplateHandlerTests
{
    private readonly Mock<ITemplateRepository> _repository;
    private readonly FindTemplateHandler _handler;

    public FindTemplateHandlerTests()
    {
        _repository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        _handler = new FindTemplateHandler(_repository.Object);
    }

    [Fact]
    public async Task HandleAsync_OwnTemplate_ReturnsExactText()
    {
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        const string text = "<Border>\r\n  own text \r\n</Border>";
        var template = ImageTemplate.Restore(userId, id, "Name", text);
        _repository.Setup(store => store.FindAsync(userId, id, CancellationToken.None)).ReturnsAsync(template);

        var result = await _handler.HandleAsync(
            new FindTemplateQuery(userId, id), CancellationToken.None);

        Assert.Equal(template, result);
    }

    [Fact]
    public async Task HandleAsync_ValidRequest_PassesOwnerIdAndCancellationToRepository()
    {
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        _repository.Setup(store => store.FindAsync(userId, id, cancellation.Token))
            .ReturnsAsync((ImageTemplate?)null);

        await _handler.HandleAsync(
            new FindTemplateQuery(userId, id), cancellation.Token);

        _repository.Verify(store => store.FindAsync(userId, id, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_AbsentAndOtherUser_ReturnSameAbsence()
    {
        var otherId = Guid.NewGuid();
        var storedId = Guid.NewGuid();
        var absentId = Guid.NewGuid();
        _repository.Setup(store => store.FindAsync(otherId, storedId, CancellationToken.None))
            .ReturnsAsync((ImageTemplate?)null);
        _repository.Setup(store => store.FindAsync(otherId, absentId, CancellationToken.None))
            .ReturnsAsync((ImageTemplate?)null);

        var otherResult = await _handler.HandleAsync(
            new FindTemplateQuery(otherId, storedId), CancellationToken.None);
        var absentResult = await _handler.HandleAsync(
            new FindTemplateQuery(otherId, absentId), CancellationToken.None);

        Assert.Null(otherResult);
        Assert.Null(absentResult);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleAsync_EmptyGuid_RejectsBeforeLookup(bool emptyUser)
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(new FindTemplateQuery(
                emptyUser ? Guid.Empty : Guid.NewGuid(),
                emptyUser ? Guid.NewGuid() : Guid.Empty), CancellationToken.None));

        Assert.Equal(emptyUser ? TemplateInputError.InvalidUserId : TemplateInputError.InvalidId,
            error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_MismatchedOwner_FailsClosed()
    {
        var requestedUserId = Guid.NewGuid();
        var id = Guid.NewGuid();
        _repository.Setup(store => store.FindAsync(requestedUserId, id, CancellationToken.None))
            .ReturnsAsync(ImageTemplate.Restore(Guid.NewGuid(), id, "Other", "private text"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.HandleAsync(
                new FindTemplateQuery(requestedUserId, id), CancellationToken.None));
    }

    [Fact]
    public async Task HandleAsync_CanceledRequest_DoesNotRead()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(new FindTemplateQuery(Guid.NewGuid(), Guid.NewGuid()),
                cancellation.Token));

        _repository.VerifyNoOtherCalls();
    }
}
