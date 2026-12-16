namespace TP.Application.Assets;

public sealed class ListAssetsHandler(IAssetRepository repository)
{
    public Task<IReadOnlyList<AssetSummary>> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        repository.ListAsync(userId, cancellationToken);
}
