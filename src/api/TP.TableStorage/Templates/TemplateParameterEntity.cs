using Azure;
using Azure.Data.Tables;

namespace TP.TableStorage.Templates;

public sealed class TemplateParameterEntity : ITableEntity
{
    public required string PartitionKey { get; set; }
    public required string RowKey { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }
    public required string Name { get; set; }
}
