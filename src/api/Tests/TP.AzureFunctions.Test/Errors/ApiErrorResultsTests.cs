using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TP.Application.Assets;
using TP.Application.Images;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.AzureFunctions.Errors;
using TP.Domain.Assets;
using TP.Domain.Rendering;
using TP.Domain.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Errors;

public sealed class ApiErrorResultsTests
{
    private const string PrivateText = "private-template-token-provider-path";

    public static IEnumerable<TheoryDataRow<string, Exception, int, string, string>> ErrorCases =>
    [
        Case("CreateAsset", new AssetInputException(), 400, "asset_invalid", "Invalid asset request"),
        Case("CreateAsset", new AssetInputException(AssetInputError.TooLarge), 413, "asset_too_large",
            "Asset is too large"),
        Case("CreateAsset", new AssetInputException(AssetInputError.Unsupported), 415, "asset_unsupported",
            "Unsupported asset type"),
        Case("CreateAsset", new AssetExistsException(), 409, "asset_exists", "Asset key already exists"),
        Case("CreateAsset", new AssetUnavailableException(), 503, "asset_unavailable", "Asset storage is unavailable"),
        Case("DeleteAsset", new AssetInputException(), 400, "asset_invalid", "Invalid asset request"),
        Case("DeleteAsset", new UnauthorizedAccessException(PrivateText), 401, "unauthorized", "Authentication required"),
        Case("DeleteAsset", new AssetUnavailableException(), 503, "asset_unavailable", "Asset storage is unavailable"),
        Case("GetAsset", new AssetInputException(), 400, "asset_invalid", "Invalid asset request"),
        Case("GetAsset", new UnauthorizedAccessException(PrivateText), 401, "unauthorized", "Authentication required"),
        Case("GetAsset", new AssetUnavailableException(), 503, "asset_unavailable", "Asset storage is unavailable"),
        Case("GetAssets", new AssetUnavailableException(), 503, "asset_unavailable", "Asset storage is unavailable"),
        Case("GetAssets", new UnauthorizedAccessException(PrivateText), 401, "unauthorized", "Authentication required"),
        Case("RenderPreview", new UnauthorizedAccessException(PrivateText), 401, "unauthorized", "Authentication required"),
        Case("RenderPreview", new AssetReferenceException(), 400, "asset_reference_invalid", "Invalid asset reference"),
        Case("CreateImage", new AssetReferenceException(), 400, "asset_reference_invalid", "Invalid asset reference"),
        Case("RenderPreview", new AssetUnavailableException(), 503, "asset_unavailable", "Asset storage is unavailable"),
        Case("CreateImage", new AssetUnavailableException(), 503, "asset_unavailable", "Asset storage is unavailable"),
        Case("CreateTemplate", new TemplateInputException(TemplateInputError.TemplateTooLarge), 413, "template_too_large",
            "Template request is too large"),
        Case("CreateTemplate", new TemplateInputException(TemplateInputError.EmptyName), 400, "template_invalid",
            "Invalid template request"),
        Case("CreateTemplate", new JsonException(PrivateText), 400, "template_invalid",
            "Invalid template request"),
        Case("UpdateTemplate", new TemplateInputException(TemplateInputError.EmptyTemplate), 400, "template_invalid",
            "Invalid template request"),
        Case("UpdateTemplate", new TemplateInputException(TemplateInputError.InvalidId), 400, "template_invalid",
            "Invalid template request"),
        Case("UpdateTemplate", new JsonException(PrivateText), 400, "template_invalid",
            "Invalid template request"),
        Case("UpdateTemplate", new TemplateInputException(TemplateInputError.TemplateTooLarge), 413, "template_too_large",
            "Template request is too large"),
        Case("UpdateTemplate", new TemplateNotFoundException(), 404, "template_not_found",
            "Template not found"),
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
        Case("GetParameters", new TemplateInputException(TemplateInputError.InvalidId), 400, "parameter_invalid",
            "Invalid template parameter request"),
        Case("CreateParameter", new ParameterInputException(), 400, "parameter_invalid",
            "Invalid template parameter request"),
        Case("UpdateParameter", new ParameterSizeException(), 413, "parameter_too_large",
            "Template parameter request is too large"),
        Case("CreateParameter", new JsonException(PrivateText), 400, "parameter_invalid",
            "Invalid template parameter request"),
        Case("UpdateParameter", new JsonException(PrivateText), 400, "parameter_invalid",
            "Invalid template parameter request"),
        Case("CreateParameter", new ParameterLimitException(), 400, "image_parameter_limit",
            "A template can have up to 4 image parameters."),
        Case("UpdateParameter", new ParameterLimitException(), 400, "image_parameter_limit",
            "A template can have up to 4 image parameters."),
        Case("UpdateParameter", new ParameterExistsException(), 409, "parameter_exists",
            "Template parameter already exists"),
        Case("GetParameters", new TemplateNotFoundException(), 404, "template_not_found",
            "Template not found"),
        Case("GetImages", new UnauthorizedAccessException(PrivateText), 401, "unauthorized",
            "Authentication required"),
        Case("GetImages", new InvalidOperationException(PrivateText), 500, "api_failed",
            "API request failed"),
        Case("CreateImage", new ParameterInputException(), 400, "image_invalid", "Invalid image request"),
        Case("CreateImage", new ImageInputException(), 400, "image_invalid",
            "Invalid image request"),
        Case("CreateImage", new InvalidRenderSizeException(), 400, "render_size_invalid",
            "Root Width and Height must be whole numbers from 1 to 4096 pixels, with at most 8294400 pixels in total."),
        Case("RenderPreview", new InvalidRenderSizeException(), 400, "render_size_invalid",
            "Root Width and Height must be whole numbers from 1 to 4096 pixels, with at most 8294400 pixels in total."),
        Case("CreateImage", new AssetInputException(), 400, "image_invalid", "Invalid image request"),
        Case("CreateImage", new AssetInputException(AssetInputError.TooLarge), 413, "image_too_large",
            "Image request is too large"),
        Case("CreateImage", new AssetInputException(AssetInputError.Unsupported), 415, "image_unsupported",
            "Unsupported image type"),
        Case("CreateImage", new TemplateUnavailableException(), 503, "image_unavailable",
            "Image creation is unavailable"),
        Case("FutureFunction", new TemplateUnavailableException(), 500, "api_failed",
            "API request failed"),
        Case("RenderPreview", new JsonException(PrivateText), 400, "preview_invalid",
            "Invalid preview request"),
        Case("RenderPreview", new TemplateInputException(TemplateInputError.EmptyTemplate), 400, "preview_invalid",
            "Invalid preview request"),
        Case("RenderPreview", new TemplateInputException(TemplateInputError.TemplateTooLarge), 413, "preview_too_large",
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
