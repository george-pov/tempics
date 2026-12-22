using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.AzureFunctions.Parameters;
using TP.Domain.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Parameters;

public sealed class GetParametersTests
{
    [Fact]
    public void RunAsync_Trigger_UsesGetParametersRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<GetParameters>(
            nameof(GetParameters.RunAsync), "get", "templates/{templateId}/parameters");

    [Fact]
    public async Task RunAsync_MixedParameters_ReturnsStoredTypes()
    {
        var token = TestContext.Current.CancellationToken;
        var owner = Guid.NewGuid();
        var templateId = Guid.NewGuid();
        var request = HttpTestRequest.SignedIn(userId: owner).Request;
        var guest = TemplateParameter.Create("Guest", ParameterType.Text);
        var photo = TemplateParameter.Create("Photo", ParameterType.Image);
        var templates = new Mock<ITemplateRepository>(MockBehavior.Strict);
        var template = Template.Restore(owner, templateId, "Event", "<Grid />", [guest, photo], "v1");
        templates.Setup(store => store.FindAsync(owner, templateId, token))
            .ReturnsAsync(template);
        var function = new GetParameters(new ListParametersHandler(
            new FindTemplateHandler(templates.Object)));

        var result = await function.RunAsync(request, templateId.ToString("D"), token);

        var response = Assert.IsType<GetParametersResponse>(Assert.IsType<OkObjectResult>(result).Value);
        var options = new JsonOptions();
        JsonConfiguration.ConfigureResponses(options);
        var body = JsonSerializer.SerializeToElement(response, options.JsonSerializerOptions);
        var items = body.GetProperty("items");
        Assert.Equal(2, items.GetArrayLength());
        Assert.False(items[0].TryGetProperty("id", out _));
        Assert.Equal("Guest", items[0].GetProperty("name").GetString());
        Assert.Equal("text", items[0].GetProperty("parameterType").GetString());
        Assert.Equal("Photo", items[1].GetProperty("name").GetString());
        Assert.Equal("image", items[1].GetProperty("parameterType").GetString());
    }
}
