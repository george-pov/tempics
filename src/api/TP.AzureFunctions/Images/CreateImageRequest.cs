using System.Text.Json;
using Microsoft.AspNetCore.Http;
using TP.Application.Images;
using TP.Domain.Assets;
using TP.Domain.Templates;

namespace TP.AzureFunctions.Images;

internal sealed record CreateImageRequest(Guid TemplateId, IReadOnlyList<ParameterValue> Values)
{
    private static readonly JsonSerializerOptions TextOptions = new(JsonSerializerDefaults.Strict);
    private const int MaxFormBytes = 128 * 1024;
    private const int MaxRequestBytes = Template.MaxImageParameters * ImageUploadPolicy.MaxImageBytes + MaxFormBytes;

    public static async Task<CreateImageRequest> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var form = await ImageUploadReader.ReadFormAsync(request, MaxRequestBytes, cancellationToken);
        ValidateSize(request.Body.Length, form.Files);
        var templateId = ReadTemplateId(form);
        var values = ReadTextValues(form);
        foreach (var file in form.Files)
        {
            var bytes = await ImageUploadReader.ReadFileAsync(file, cancellationToken);
            values.Add(new ParameterValue(file.Name, bytes));
        }

        return new CreateImageRequest(templateId, values);
    }

    private static void ValidateSize(long requestBytes, IFormFileCollection files)
    {
        if (files.Count > Template.MaxImageParameters || requestBytes - files.Sum(file => file.Length) > MaxFormBytes)
        {
            throw new AssetInputException(AssetInputError.TooLarge);
        }
    }

    private static Guid ReadTemplateId(IFormCollection form)
    {
        if (!Guid.TryParse(form["templateId"].ToString(), out var id) || id == Guid.Empty)
        {
            throw new ImageInputException();
        }

        return id;
    }

    private static List<ParameterValue> ReadTextValues(IFormCollection form)
    {
        // Multipart field keys are case-insensitive. JSON preserves distinct names like Guest and guest.
        if (form.Count == 1)
        {
            return [];
        }

        if (form.Count != 2 || !form.TryGetValue("text", out var text) || text.Count != 1)
        {
            throw new ImageInputException();
        }

        try
        {
            var values = JsonSerializer.Deserialize<Dictionary<string, string>>(text.ToString(), TextOptions)
                ?? throw new ImageInputException();
            return values.Select(item => new ParameterValue(item.Key, item.Value)).ToList();
        }
        catch (JsonException)
        {
            throw new ImageInputException();
        }
    }
}
