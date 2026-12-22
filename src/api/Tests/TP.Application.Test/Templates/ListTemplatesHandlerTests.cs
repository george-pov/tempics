using Moq;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Templates;

public sealed class ListTemplatesHandlerTests
{
    private readonly Mock<ITemplateRepository> _repository;
    private readonly ListTemplatesHandler _handler;

    public ListTemplatesHandlerTests()
    {
        _repository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        _handler = new ListTemplatesHandler(_repository.Object);
    }

    [Fact]
    public async Task HandleAsync_EmptyList_ReturnsNoItems()
    {
        var userId = Guid.NewGuid();
        _repository.Setup(store => store.ListAsync(userId, CancellationToken.None)).ReturnsAsync([]);

        var result = await _handler.HandleAsync(
            new ListTemplatesQuery(userId),
            CancellationToken.None);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task HandleAsync_MoreThanOneThousandItems_ReturnsAllMetadata()
    {
        var userId = Guid.NewGuid();
        var expected = Enumerable.Range(1, 1_001)
            .Select(index => new TemplateSummary(Guid.NewGuid(), $"Name {index}"))
            .ToArray();
        _repository.Setup(store => store.ListAsync(userId, CancellationToken.None)).ReturnsAsync(expected);

        var result = await _handler.HandleAsync(
            new ListTemplatesQuery(userId), CancellationToken.None);

        Assert.Equal(expected, result.Items);
    }

    [Fact]
    public async Task HandleAsync_EmptyUserId_RejectsWithoutQuery()
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(new ListTemplatesQuery(Guid.Empty),
                CancellationToken.None));

        Assert.Equal(TemplateInputError.InvalidUserId, error.Error);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_InvalidMetadata_FailsClosed()
    {
        _repository.Setup(store => store.ListAsync(It.IsAny<Guid>(), CancellationToken.None))
            .ReturnsAsync([new TemplateSummary(Guid.Empty, "Name")]);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.HandleAsync(
                new ListTemplatesQuery(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task HandleAsync_CanceledRequest_DoesNotQuery()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(new ListTemplatesQuery(Guid.NewGuid()),
                cancellation.Token));

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_ActiveRequest_PassesUserAndCancellationToRepository()
    {
        var userId = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();

        _repository.Setup(store => store.ListAsync(userId, cancellation.Token)).ReturnsAsync([]);

        await _handler.HandleAsync(
            new ListTemplatesQuery(userId), cancellation.Token);

        _repository.Verify(store => store.ListAsync(userId, cancellation.Token), Times.Once);
    }
}
