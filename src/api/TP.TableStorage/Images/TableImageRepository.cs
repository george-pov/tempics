using Azure;
using Azure.Data.Tables;
using TP.Application.Images;

namespace TP.TableStorage.Images;

public sealed class TableImageRepository(TableClient tableClient) : IImageRepository
{
    internal const string TableName = "Images";

    private static readonly string[] SummaryColumns =
    [
        nameof(ImageEntity.RowKey),
        nameof(ImageEntity.Filename),
        nameof(ImageEntity.CreatedUtc),
        nameof(ImageEntity.TemplateName)
    ];

    private static readonly string[] FileColumns = [nameof(ImageEntity.Filename), nameof(ImageEntity.BlobName)];

    public Task CreateAsync(
        Guid userId, ImageSummary image, string blobName, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);

        var row = new ImageEntity
        {
            PartitionKey = userId.ToString("D"),
            RowKey = image.Id.ToString("D"),
            Filename = image.Filename,
            CreatedUtc = image.CreatedUtc,
            TemplateName = image.TemplateName,
            BlobName = blobName
        };
        return tableClient.AddEntityAsync(row, cancellationToken);
    }

    public async Task<IReadOnlyList<ImageSummary>> ListAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);

        var rows = GetRows(userId, cancellationToken);

        var items = new List<ImageSummary>();
        await foreach (var row in rows)
        {
            items.Add(new ImageSummary(
                Guid.ParseExact(row.RowKey, "D"),
                row.Filename,
                row.CreatedUtc,
                row.TemplateName));
        }

        return items
            .OrderByDescending(item => item.CreatedUtc)
            .ThenBy(item => item.Id)
            .ToList();
    }

    private IAsyncEnumerable<ImageEntity> GetRows(Guid userId, CancellationToken cancellationToken) =>
        tableClient.QueryAsync<ImageEntity>(
            row => row.PartitionKey == userId.ToString("D"),
            select: SummaryColumns,
            cancellationToken: cancellationToken);

    public async Task<ImageFile?> FindFileAsync(Guid userId, Guid imageId, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(imageId, Guid.Empty);

        try
        {
            var response = await tableClient.GetEntityAsync<ImageEntity>(
                userId.ToString("D"), imageId.ToString("D"), FileColumns, cancellationToken);
            return new ImageFile(response.Value.Filename, response.Value.BlobName);
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    public Task DeleteAsync(Guid userId, Guid imageId, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(imageId, Guid.Empty);

        return tableClient.DeleteEntityAsync(
            userId.ToString("D"), imageId.ToString("D"), cancellationToken: cancellationToken);
    }
}
