using Microsoft.AspNetCore.Http;
using TP.Application.Images;
using TP.Domain.Assets;
using TP.Domain.Templates;

namespace TP.AzureFunctions.Images;

internal sealed record CreateImageRequest(Guid TemplateId, IReadOnlyList<ParameterValue> Values)
{
    private const int MaxFormBytes = 128 * 1024;
    private const int MaxRequestBytes = TemplateParameters.MaxImages * ImageUploadPolicy.MaxImageBytes + MaxFormBytes;

    public static async Task<CreateImageRequest> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var form = await ImageUploadReader.ReadFormAsync(request, MaxRequestBytes, cancellationToken);
        ValidateSize(request.Body.Length, form.Files);
        var templateId = ParseId(form["templateId"].ToString());
        var values = ReadTextValues(form);
        foreach (var file in form.Files)
        {
            var id = ParseId(file.Name);
            var bytes = await ImageUploadReader.ReadFileAsync(file, cancellationToken);
            values.Add(new ParameterValue(id, bytes));
        }

        return new CreateImageRequest(templateId, values);
    }

    private static void ValidateSize(long requestBytes, IFormFileCollection files)
    {
        if (files.Count > TemplateParameters.MaxImages || requestBytes - files.Sum(file => file.Length) > MaxFormBytes)
        {
            throw new AssetInputException(AssetInputError.TooLarge);
        }
    }

    private static List<ParameterValue> ReadTextValues(IFormCollection form)
    {
        var values = new List<ParameterValue>();
        foreach (var (name, text) in form)
        {
            if (name.Equals("templateId", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (text.Count != 1)
            {
                throw new ImageInputException();
            }

            values.Add(new ParameterValue(ParseId(name), text[0]));
        }

        return values;
    }

    private static Guid ParseId(string value)
    {
        if (!Guid.TryParse(value, out var id) || id == Guid.Empty)
        {
            throw new ImageInputException();
        }

        return id;
    }
}
