using TP.Domain.Assets;

namespace TP.Domain.Templates;

public sealed record ParameterValue
{
    public ParameterValue(string name, string? text)
    {
        if (!NameValidator.IsValid(name) || string.IsNullOrWhiteSpace(text))
        {
            throw new ParameterInputException();
        }

        Name = name;
        Text = text;
    }

    public ParameterValue(string name, ReadOnlyMemory<byte> imageBytes)
    {
        if (!NameValidator.IsValid(name) || imageBytes.IsEmpty)
        {
            throw new ParameterInputException();
        }

        ImageUploadPolicy.ValidateSize(imageBytes.Length);
        Name = name;
        ImageBytes = imageBytes;
    }

    public string Name { get; }
    public string? Text { get; }
    public ReadOnlyMemory<byte> ImageBytes { get; }
    public ParameterType ParameterType => Text is null ? ParameterType.Image : ParameterType.Text;
}
