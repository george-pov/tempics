using TP.Domain.Templates;

namespace TP.Application.Templates;

internal static class TemplateFactory
{
    public static ImageTemplate Create(Guid userId, Guid id, string? name, string? template)
    {
        try
        {
            return ImageTemplate.Create(userId, id, name, template);
        }
        catch (TemplateFieldException exception)
        {
            throw new TemplateInputException(exception.Error switch
            {
                TemplateFieldError.EmptyName => TemplateInputError.EmptyName,
                TemplateFieldError.NameTooLong => TemplateInputError.NameTooLong,
                TemplateFieldError.InvalidNameCharacters => TemplateInputError.InvalidNameCharacters,
                TemplateFieldError.EmptyTemplate => TemplateInputError.EmptyTemplate,
                TemplateFieldError.TemplateTooLarge => TemplateInputError.TemplateTooLarge,
                _ => throw new InvalidOperationException("Unknown template field error.", exception)
            });
        }
    }
}
