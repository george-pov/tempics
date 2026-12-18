namespace TP.Domain.Templates;

public sealed class TemplateBindings
{
    private readonly Dictionary<string, string> _text = [];
    private readonly Dictionary<string, ReadOnlyMemory<byte>> _images = [];

    internal TemplateBindings()
    {
        Text = _text.AsReadOnly();
        Images = _images.AsReadOnly();
    }

    public IReadOnlyDictionary<string, string> Text { get; }
    public IReadOnlyDictionary<string, ReadOnlyMemory<byte>> Images { get; }

    internal void Add(TemplateParameter parameter, ParameterValue value)
    {
        if (parameter.ParameterType != value.ParameterType)
        {
            throw new ParameterInputException();
        }

        if (value.Text is string text)
        {
            _text.Add(parameter.Name, text);
        }
        else
        {
            _images.Add(parameter.Name, value.ImageBytes);
        }
    }
}
