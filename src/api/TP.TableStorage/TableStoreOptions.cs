namespace TP.TableStorage;

public sealed class TableStoreOptions
{
    public const string SectionName = "TemplateStore";

    public string? ConnectionString { get; set; }

    public string? TableServiceUri { get; set; }

    public bool CreateResourcesIfMissing { get; set; }
}
