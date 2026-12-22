using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TP.Application.Assets;
using TP.Application.Images;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.AzureFunctions.Assets;
using TP.AzureFunctions.Images;
using TP.AzureFunctions.Parameters;
using TP.AzureFunctions.Rendering;
using TP.AzureFunctions.Templates;
using TP.Domain.Assets;
using TP.Domain.Rendering;
using TP.Domain.Templates;

namespace TP.AzureFunctions.Errors;

public static class ApiErrorResults
{
    public static ObjectResult AssetNotFound(HttpRequest request) =>
        Create(request, StatusCodes.Status404NotFound, "Asset not found", "asset_not_found");

    public static ObjectResult AssetUnavailable(HttpRequest request) =>
        Create(request, StatusCodes.Status503ServiceUnavailable, "Asset storage is unavailable", "asset_unavailable");

    public static ObjectResult BadRequest(HttpRequest request) =>
        Create(request, StatusCodes.Status400BadRequest, "Invalid template request", "template_invalid");

    public static ObjectResult TooLarge(HttpRequest request) =>
        Create(request, StatusCodes.Status413PayloadTooLarge, "Template request is too large", "template_too_large");

    public static ObjectResult NotFound(HttpRequest request) =>
        Create(request, StatusCodes.Status404NotFound, "Template not found", "template_not_found");

    public static ObjectResult ParameterInvalid(HttpRequest request) =>
        Create(request, StatusCodes.Status400BadRequest,
            "Invalid template parameter request", "parameter_invalid");

    public static ObjectResult ParameterTooLarge(HttpRequest request) =>
        Create(request, StatusCodes.Status413PayloadTooLarge,
            "Template parameter request is too large", "parameter_too_large");

    public static ObjectResult ParameterNotFound(HttpRequest request) =>
        Create(request, StatusCodes.Status404NotFound,
            "Template parameter not found", "parameter_not_found");

    public static ObjectResult ImageRequestInvalid(HttpRequest request) =>
        Create(request, StatusCodes.Status400BadRequest, "Invalid image request", "image_invalid");

    public static ObjectResult ImageRequestTooLarge(HttpRequest request) =>
        Create(request, StatusCodes.Status413PayloadTooLarge, "Image request is too large", "image_too_large");

    public static ObjectResult ImageUnavailable(HttpRequest request) =>
        Create(request, StatusCodes.Status503ServiceUnavailable, "Image creation is unavailable", "image_unavailable");

    public static ObjectResult ImageNotFound(HttpRequest request) =>
        Create(request, StatusCodes.Status404NotFound, "Image not found", "image_not_found");

    public static ObjectResult PreviewInvalid(HttpRequest request) =>
        Create(request, StatusCodes.Status400BadRequest,
            "Invalid preview request", "preview_invalid");

    public static ObjectResult PreviewTooLarge(HttpRequest request) =>
        Create(request, StatusCodes.Status413PayloadTooLarge,
            "Preview request is too large", "preview_too_large");

    public static ObjectResult FromException(
        HttpRequest request, Exception exception, string functionName)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return (functionName, exception) switch
        {
            (nameof(CreateAsset) or nameof(DeleteAsset) or nameof(GetAssets) or nameof(GetAsset), _) =>
                FromAssetException(request, exception),
            (nameof(RenderPreview) or nameof(CreateImage), InvalidRenderSizeException error) =>
                Create(request, StatusCodes.Status400BadRequest, error.Message, "render_size_invalid"),
            (nameof(RenderPreview) or nameof(CreateImage), AssetReferenceException) =>
                Create(request, StatusCodes.Status400BadRequest, "Invalid asset reference", "asset_reference_invalid"),
            (nameof(RenderPreview) or nameof(CreateImage), AssetUnavailableException) => AssetUnavailable(request),
            (nameof(RenderPreview), UnauthorizedAccessException) => Unauthorized(request),
            (nameof(RenderPreview), _) => FromPreviewException(request, exception),
            (nameof(CreateTemplate) or nameof(UpdateTemplate), JsonException) => BadRequest(request),
            (nameof(CreateTemplate) or nameof(UpdateTemplate) or nameof(GetTemplates) or
                nameof(GetTemplate) or nameof(DeleteTemplate), _) => FromTemplateException(request, exception),
            (nameof(GetParameters) or nameof(CreateParameter) or nameof(UpdateParameter) or
                nameof(DeleteParameter), _) => FromParameterException(request, exception),
            (nameof(CreateImage) or nameof(GetImage) or nameof(GetImages) or nameof(DeleteImage),
                UnauthorizedAccessException) => Unauthorized(request),
            (nameof(CreateImage), AssetInputException { Error: AssetInputError.TooLarge }) => ImageRequestTooLarge(request),
            (nameof(CreateImage), AssetInputException { Error: AssetInputError.Unsupported }) =>
                Create(request, StatusCodes.Status415UnsupportedMediaType, "Unsupported image type", "image_unsupported"),
            (nameof(CreateImage), AssetInputException or ImageInputException or ParameterInputException) =>
                ImageRequestInvalid(request),
            (nameof(CreateImage), TemplateNotFoundException) => NotFound(request),
            (nameof(CreateImage), TemplateUnavailableException) => ImageUnavailable(request),
            _ => Create(request, StatusCodes.Status500InternalServerError,
                "API request failed", "api_failed")
        };
    }

    private static ObjectResult FromAssetException(HttpRequest request, Exception exception) =>
        exception switch
        {
            UnauthorizedAccessException => Unauthorized(request),
            AssetUnavailableException => AssetUnavailable(request),
            AssetExistsException => Create(request, StatusCodes.Status409Conflict,
                "Asset key already exists", "asset_exists"),
            AssetInputException { Error: AssetInputError.TooLarge } => Create(request,
                StatusCodes.Status413PayloadTooLarge, "Asset is too large", "asset_too_large"),
            AssetInputException { Error: AssetInputError.Unsupported } => Create(request,
                StatusCodes.Status415UnsupportedMediaType, "Unsupported asset type", "asset_unsupported"),
            AssetInputException => Create(request, StatusCodes.Status400BadRequest,
                "Invalid asset request", "asset_invalid"),
            _ => Create(request, StatusCodes.Status500InternalServerError, "Asset operation failed", "asset_failed")
        };

    private static ObjectResult FromPreviewException(HttpRequest request, Exception exception) =>
        exception switch
        {
            TemplateInputException { Error: TemplateInputError.TemplateTooLarge } => PreviewTooLarge(request),
            JsonException or TemplateInputException => PreviewInvalid(request),
            _ => Create(request, StatusCodes.Status500InternalServerError,
                "Preview rendering failed", "preview_failed")
        };

    private static ObjectResult FromTemplateException(HttpRequest request, Exception exception) =>
        exception switch
        {
            TemplateInputException { Error: TemplateInputError.TemplateTooLarge } => TooLarge(request),
            TemplateInputException => BadRequest(request),
            TemplateNotFoundException => NotFound(request),
            UnauthorizedAccessException => Unauthorized(request),
            TemplateUnavailableException => Create(request, StatusCodes.Status503ServiceUnavailable,
                "Template storage is unavailable", "template_unavailable"),
            _ => Create(request, StatusCodes.Status500InternalServerError,
                "Template operation failed", "template_failed")
        };

    private static ObjectResult FromParameterException(HttpRequest request, Exception exception) =>
        exception switch
        {
            JsonException or ParameterInputException or TemplateInputException => ParameterInvalid(request),
            ParameterSizeException => ParameterTooLarge(request),
            ParameterExistsException => Create(request, StatusCodes.Status409Conflict,
                "Template parameter already exists", "parameter_exists"),
            ParameterLimitException limit => Create(request, StatusCodes.Status400BadRequest,
                limit.Message, "image_parameter_limit"),
            _ => FromTemplateException(request, exception)
        };

    private static ObjectResult Unauthorized(HttpRequest request) =>
        Create(request, StatusCodes.Status401Unauthorized, "Authentication required", "unauthorized");

    private static ObjectResult Create(HttpRequest request, int status, string title, string code)
    {
        var problem = new ProblemDetails
        {
            Status = status, Title = title,
            Extensions =
            {
                ["code"] = code,
                ["correlationId"] = request.HttpContext.TraceIdentifier
            }
        };
        return new ObjectResult(problem)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" }
        };
    }
}
