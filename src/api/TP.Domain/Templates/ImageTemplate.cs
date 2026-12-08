namespace TP.Domain.Templates;

public sealed record ImageTemplate
{
    private ImageTemplate(Guid userId, Guid id, string name, string template)
    {
        UserId = userId;
        Id = id;
        Name = name;
        Template = template;
    }

    public Guid UserId { get; }
    public Guid Id { get; }
    public string Name { get; }
    public string Template { get; }

    public static ImageTemplate Create(Guid userId, Guid id, string? name, string? template)
    {
        var fields = TemplateFields.Parse(name, template);
        return new ImageTemplate(userId, id, fields.Name, fields.Template);
    }

    // Stored templates may predate the current write rules.
    public static ImageTemplate Restore(Guid userId, Guid id, string name, string template) =>
        new(userId, id, name, template);
}
