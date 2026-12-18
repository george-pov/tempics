using TP.Domain.Assets;

namespace TP.Domain.Templates;

public sealed record ParameterValue
{
    public ParameterValue(Guid parameterId, string? text)
    {
        if (parameterId == Guid.Empty || string.IsNullOrWhiteSpace(text))
        {
            throw new ParameterInputException();
        }

        ParameterId = parameterId;
        Text = text;
    }

    public ParameterValue(Guid parameterId, ReadOnlyMemory<byte> imageBytes)
    {
        if (parameterId == Guid.Empty || imageBytes.IsEmpty)
        {
            throw new ParameterInputException();
        }

        ImageUploadPolicy.ValidateSize(imageBytes.Length);
        ParameterId = parameterId;
        ImageBytes = imageBytes;
    }

    public Guid ParameterId { get; }
    public string? Text { get; }
    public ReadOnlyMemory<byte> ImageBytes { get; }
    public ParameterType ParameterType => Text is null ? ParameterType.Image : ParameterType.Text;
}
