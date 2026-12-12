using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Templates;
using TP.AzureFunctions.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Templates;

public sealed class CreateTemplateTests
{
    [Fact]
    public async Task RunAsync_ValidRequest_ReturnsCreatedTemplate()
    {
        var context = HttpTestRequest.SignedIn("""{"name":"Invitation","template":"<Border />"}""");
        var handler = new CreateTemplateHandler(Mock.Of<ITemplateRepository>());

        var response = await new CreateTemplate(handler)
            .RunAsync(context.Request, TestContext.Current.CancellationToken);

        var result = Assert.IsType<CreatedResult>(response);
        Assert.Equal(StatusCodes.Status201Created, result.StatusCode);
        var summary = Assert.IsType<CreateTemplateResponse>(result.Value);
        Assert.NotEqual(Guid.Empty, summary.Id);
        Assert.Equal("Invitation", summary.Name);
    }

    [Theory]
    [InlineData("{not-json")]
    [InlineData("{\"name\":\"X\",\"template\":\"A\",\"userId\":\"evil\"}")]
    public async Task RunAsync_InvalidJson_ThrowsWithoutWrite(string json)
    {
        var context = HttpTestRequest.SignedIn(json);

        await Assert.ThrowsAsync<JsonException>(() =>
            new CreateTemplate(null!)
                .RunAsync(context.Request, CancellationToken.None));
    }

    [Fact]
    public async Task RunAsync_NullPayload_ReturnsBadRequestWithoutWrite()
    {
        var context = HttpTestRequest.SignedIn("null");

        var result = await new CreateTemplate(null!)
            .RunAsync(context.Request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RunAsync_OversizedBody_RejectsWithoutWrite()
    {
        var context = HttpTestRequest.SignedIn(new string('x', 128 * 1024 + 1));

        var result = await new CreateTemplate(null!)
            .RunAsync(context.Request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RunAsync_Canceled_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var context = HttpTestRequest.SignedIn("{\"name\":\"X\",\"template\":\"Y\"}");
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new CreateTemplate(null!)
                .RunAsync(context.Request, cancellation.Token));
    }

    [Fact]
    public void RunAsync_Trigger_UsesPostTemplatesRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<CreateTemplate>(nameof(CreateTemplate.RunAsync), "post", "templates");
}
