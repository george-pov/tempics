using TP.Domain.Templates;

namespace TP.Domain.Images;

public sealed record GeneratedImage
{
    private GeneratedImage(Guid id, Guid userId, string filename, DateTimeOffset createdUtc, string templateName)
    {
        Id = id;
        UserId = userId;
        Filename = filename;
        CreatedUtc = createdUtc;
        TemplateName = templateName;
    }

    public Guid Id { get; }
    public Guid UserId { get; }
    public string Filename { get; }
    public DateTimeOffset CreatedUtc { get; }
    public string TemplateName { get; }

    public static GeneratedImage Create(Template template, Guid id, DateTimeOffset createdAt)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);

        var createdUtc = createdAt.ToUniversalTime();
        var prefix = template.Name.Replace(' ', '-');
        var filename = FormattableString.Invariant($"{prefix}-{id:D}-{createdUtc:yyyyMMdd'T'HHmmssfff'Z'}.png");
        return new GeneratedImage(id, template.UserId, filename, createdUtc, template.Name);
    }
}
