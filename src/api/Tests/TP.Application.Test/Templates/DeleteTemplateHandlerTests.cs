using Moq;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Templates;

public sealed class DeleteTemplateHandlerTests
{
    private readonly Mock<ITemplateRepository> _repository;
    private readonly DeleteTemplateHandler _handler;

    public DeleteTemplateHandlerTests()
    {
        _repository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        _handler = new DeleteTemplateHandler(_repository.Object);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleAsync_RepositoryResult_ReturnsResult(bool exists)
    {
        _repository.Setup(store => store.DeleteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(exists);

        var result = await _handler.HandleAsync(
            new DeleteTemplateCommand(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(exists, result);
    }

    [Fact]
    public async Task HandleAsync_ValidRequest_ForwardsOwnerIdAndCancellation()
    {
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        _repository.Setup(store => store.DeleteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        using var cancellation = new CancellationTokenSource();

        await _handler.HandleAsync(
            new DeleteTemplateCommand(userId, id), cancellation.Token);

        _repository.Verify(store => store.DeleteAsync(userId, id, cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleAsync_EmptyGuid_RejectsBeforeRepository(bool emptyUser)
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(
                new DeleteTemplateCommand(
                    emptyUser ? Guid.Empty : Guid.NewGuid(),
                    emptyUser ? Guid.NewGuid() : Guid.Empty),
                CancellationToken.None));

        Assert.Equal(emptyUser ? TemplateInputError.InvalidUserId : TemplateInputError.InvalidId,
            error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_CanceledRequest_DoesNotDelete()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(
                new DeleteTemplateCommand(Guid.NewGuid(), Guid.NewGuid()),
                cancellation.Token));

        _repository.VerifyNoOtherCalls();
    }
}
