using Azure;
using Azure.Data.Tables;
using TP.Domain.Templates;

namespace TP.TableStorage.Templates;

public sealed class TemplateParameterEntity : ITableEntity
{
    public required string PartitionKey { get; set; }
    public required string RowKey { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }
    public required string Name { get; set; }
    public required string ParameterType { get; set; }

    internal static TemplateParameterEntity FromParameter(string partition, TemplateParameter parameter) => new()
    {
        PartitionKey = partition,
        RowKey = parameter.Id.ToString("D"),
        Name = parameter.Name,
        ParameterType = parameter.ParameterType.ToString()
    };

    internal TemplateParameter ToParameter() =>
        TemplateParameter.Restore(Guid.Parse(RowKey), Name, Enum.Parse<ParameterType>(ParameterType));
}
