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
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest", ParameterType.Text);
        var photo = TemplateParameter.Create(Guid.NewGuid(), "Photo", ParameterType.Image);
        var templates = new Mock<ITemplateRepository>(MockBehavior.Strict);
        templates.Setup(store => store.FindAsync(owner, templateId, token))
            .ReturnsAsync(Template.Restore(owner, templateId, "Event", "<Grid />"));
        var parameters = new Mock<IParameterRepository>(MockBehavior.Strict);
        parameters.Setup(store => store.GetAsync(owner, templateId, token))
            .ReturnsAsync(new ParameterSnapshot(new TemplateParameters([guest, photo]), null));
        var function = new GetParameters(new ListParametersHandler(
            new FindTemplateHandler(templates.Object), parameters.Object));

        var result = await function.RunAsync(request, templateId.ToString("D"), token);

        var response = Assert.IsType<GetParametersResponse>(Assert.IsType<OkObjectResult>(result).Value);
        var options = new JsonOptions();
        JsonConfiguration.ConfigureResponses(options);
        var body = JsonSerializer.SerializeToElement(response, options.JsonSerializerOptions);
        var items = body.GetProperty("items").EnumerateArray()
            .ToDictionary(item => item.GetProperty("id").GetGuid());
        Assert.Equal("Guest", items[guest.Id].GetProperty("name").GetString());
        Assert.Equal("text", items[guest.Id].GetProperty("parameterType").GetString());
        Assert.Equal("Photo", items[photo.Id].GetProperty("name").GetString());
        Assert.Equal("image", items[photo.Id].GetProperty("parameterType").GetString());
    }
}
