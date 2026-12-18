using Moq;
using TP.Application.Assets;
using TP.Domain.Assets;
using Xunit;

namespace TP.Application.Test.Assets;

public sealed class DeleteAssetHandlerTests
{
    private readonly Mock<IAssetRepository> _repository = new(MockBehavior.Strict);
    private readonly DeleteAssetHandler _handler;

    public DeleteAssetHandlerTests()
    {
        _handler = new DeleteAssetHandler(_repository.Object);
    }

    [Fact]
    public async Task HandleAsync_Cancelled_SkipsStorage()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(Guid.NewGuid(), AssetKey.Parse("Logo"), new CancellationToken(true)));
        _repository.VerifyNoOtherCalls();
    }
}
