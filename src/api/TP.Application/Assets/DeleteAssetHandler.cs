using TP.Domain.Assets;

namespace TP.Application.Assets;

public sealed class DeleteAssetHandler(IAssetRepository repository)
{
    public Task<bool> HandleAsync(Guid userId, AssetKey key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return repository.DeleteAsync(userId, key, cancellationToken);
    }
}
