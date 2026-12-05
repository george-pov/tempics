using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TP.Application.Rendering;
using TP.Application.Templates;
using TP.AzureFunctions.Images;
using TP.AzureFunctions.Rendering;
using TP.AzureFunctions.Templates;
using TP.TableStorage.Templates;

namespace TP.AzureFunctions.Errors;

public static class ApiErrorResults
{
    public static ObjectResult BadRequest(HttpRequest request) =>
        Create(request, StatusCodes.Status400BadRequest, "Invalid template request", "template_invalid");

    public static ObjectResult TooLarge(HttpRequest request) =>
        Create(request, StatusCodes.Status413PayloadTooLarge, "Template request is too large", "template_too_large");

    public static ObjectResult NotFound(HttpRequest request) =>
        Create(request, StatusCodes.Status404NotFound, "Template not found", "template_not_found");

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
            (nameof(RenderSample), _) => Create(request, StatusCodes.Status500InternalServerError,
                "Image rendering failed", "render_failed"),
            (nameof(RenderPreview), _) => FromPreviewException(request, exception),
            (nameof(CreateTemplate) or nameof(UpdateTemplate), JsonException) => BadRequest(request),
            (nameof(CreateTemplate) or nameof(UpdateTemplate) or nameof(ListTemplates) or
                nameof(GetTemplate) or nameof(DeleteTemplate), _) => FromTemplateException(request, exception),
            (nameof(ListImages), UnauthorizedAccessException) => Unauthorized(request),
            _ => Create(request, StatusCodes.Status500InternalServerError,
                "API request failed", "api_failed")
        };
    }

    private static ObjectResult FromPreviewException(HttpRequest request, Exception exception) =>
        exception switch
        {
            PreviewInputException { Error: PreviewInputError.TooLarge } => PreviewTooLarge(request),
            JsonException or PreviewInputException => PreviewInvalid(request),
            _ => Create(request, StatusCodes.Status500InternalServerError,
                "Preview rendering failed", "preview_failed")
        };

    private static ObjectResult FromTemplateException(HttpRequest request, Exception exception) =>
        exception switch
        {
            TemplateInputException { Error: TemplateInputError.TemplateTooLarge } => TooLarge(request),
            TemplateInputException => BadRequest(request),
            UnauthorizedAccessException => Unauthorized(request),
            TemplateUnavailableException => Create(request, StatusCodes.Status503ServiceUnavailable,
                "Template storage is unavailable", "template_unavailable"),
            _ => Create(request, StatusCodes.Status500InternalServerError,
                "Template operation failed", "template_failed")
        };

    private static ObjectResult Unauthorized(HttpRequest request) =>
        Create(request, StatusCodes.Status401Unauthorized, "Authentication required", "unauthorized");

    private static ObjectResult Create(HttpRequest request, int status, string title, string code)
    {
        var problem = new ProblemDetails { Status = status, Title = title };
        problem.Extensions["code"] = code;
        problem.Extensions["correlationId"] = request.HttpContext.TraceIdentifier;
        return new ObjectResult(problem)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" }
        };
    }
}
