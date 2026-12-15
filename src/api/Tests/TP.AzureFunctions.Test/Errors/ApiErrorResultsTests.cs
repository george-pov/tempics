using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TP.Application.Images;
using TP.Application.Parameters;
using TP.Application.Rendering;
using TP.Application.Templates;
using TP.AzureFunctions.Errors;
using TP.Domain.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Errors;

public sealed class ApiErrorResultsTests
{
    private const string PrivateText = "private-template-token-provider-path";

    public static IEnumerable<TheoryDataRow<string, Exception, int, string, string>> ErrorCases =>
    [
        Case("CreateTemplate", new TemplateInputException(TemplateInputError.TemplateTooLarge), 413, "template_too_large",
            "Template request is too large"),
        Case("CreateTemplate", new TemplateInputException(TemplateInputError.EmptyName), 400, "template_invalid",
            "Invalid template request"),
        Case("CreateTemplate", new JsonException(PrivateText), 400, "template_invalid",
            "Invalid template request"),
        Case("UpdateTemplate", new JsonException(PrivateText), 400, "template_invalid",
            "Invalid template request"),
        Case("UpdateTemplate", new TemplateInputException(TemplateInputError.TemplateTooLarge), 413, "template_too_large",
            "Template request is too large"),
        Case("UpdateTemplate", new TemplateUnavailableException(), 503, "template_unavailable",
            "Template storage is unavailable"),
        Case("UpdateTemplate", new InvalidOperationException(PrivateText), 500, "template_failed",
            "Template operation failed"),
        Case("GetTemplate", new UnauthorizedAccessException(PrivateText), 401, "unauthorized",
            "Authentication required"),
        Case("GetTemplates", new TemplateUnavailableException(), 503, "template_unavailable",
            "Template storage is unavailable"),
        Case("DeleteTemplate", new TemplateUnavailableException(), 503, "template_unavailable",
            "Template storage is unavailable"),
        Case("DeleteTemplate", new InvalidOperationException(PrivateText), 500, "template_failed",
            "Template operation failed"),
        Case("GetTemplates", new JsonException(PrivateText), 500, "template_failed",
            "Template operation failed"),
        Case("CreateParameter", new ParameterInputException(), 400, "parameter_invalid",
            "Invalid template parameter request"),
        Case("RenameParameter", new ParameterExistsException(), 409, "parameter_exists",
            "Template parameter already exists"),
        Case("GetParameters", new TemplateNotFoundException(), 404, "template_not_found",
            "Template not found"),
        Case("GetImages", new UnauthorizedAccessException(PrivateText), 401, "unauthorized",
            "Authentication required"),
        Case("GetImages", new InvalidOperationException(PrivateText), 500, "api_failed",
            "API request failed"),
        Case("CreateImage", new ImageInputException(), 400, "image_invalid",
            "Invalid image request"),
        Case("CreateImage", new TemplateUnavailableException(), 503, "image_unavailable",
            "Image creation is unavailable"),
        Case("FutureFunction", new TemplateUnavailableException(), 500, "api_failed",
            "API request failed"),
        Case("RenderPreview", new JsonException(PrivateText), 400, "preview_invalid",
            "Invalid preview request"),
        Case("RenderPreview", new PreviewInputException(PreviewInputError.Invalid), 400, "preview_invalid",
            "Invalid preview request"),
        Case("RenderPreview", new PreviewInputException(PreviewInputError.TooLarge), 413, "preview_too_large",
            "Preview request is too large"),
        Case("RenderPreview", new InvalidOperationException(PrivateText), 500, "preview_failed",
            "Preview rendering failed"),
    ];

    [Theory]
    [MemberData(nameof(ErrorCases), DisableDiscoveryEnumeration = true)]
    public void FromException_KnownError_ReturnsExpectedProblem(
        string function, Exception error, int status, string code, string title)
    {
        var request = new DefaultHttpContext().Request;

        var result = ApiErrorResults.FromException(request, error, function);

        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal(status, result.StatusCode);
        Assert.Equal(code, problem.Extensions["code"]);
        Assert.Equal(title, problem.Title);
    }

    private static TheoryDataRow<string, Exception, int, string, string> Case(
        string function, Exception error, int status, string code, string title) =>
        new(function, error, status, code, title)
        {
            TestDisplayName = $"FromException_{function}_{error.GetType().Name}_{code}"
        };
}
