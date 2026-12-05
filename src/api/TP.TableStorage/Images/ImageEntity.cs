using Azure;
using Azure.Data.Tables;

namespace TP.TableStorage.Images;

public sealed class ImageEntity : ITableEntity
{
    public required string PartitionKey { get; set; }
    public required string RowKey { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }
    public required string Filename { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public required string TemplateName { get; set; }
    public required string BlobName { get; set; }
}
