namespace TP.Domain.Templates;

public sealed record Template
{
    private Template(Guid userId, Guid id, string name, string axaml)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);

        UserId = userId;
        Id = id;
        Name = name;
        Axaml = axaml;
    }

    public Guid UserId { get; }
    public Guid Id { get; }
    public string Name { get; }
    public string Axaml { get; }

    public static Template Create(Guid userId, Guid id, string? name, string? axaml)
    {
        var fields = TemplateFields.Parse(name, axaml);
        return new Template(userId, id, fields.Name, fields.Markup.Value);
    }

    // Stored templates may predate the current write rules.
    public static Template Restore(Guid userId, Guid id, string name, string axaml) =>
        new(userId, id, name, axaml);
}
