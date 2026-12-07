using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging.Abstractions;
using TP.AzureFunctions.Errors;
using Xunit;

namespace TP.AzureFunctions.Test.Errors;

public sealed class ApiExceptionMiddlewareTests
{
    private const string PrivateText = "private-template-token-provider-path";

    [Fact]
    public async Task Invoke_ListTemplatesProviderFailure_ReturnsSafeServerProblem()
    {
        var http = HttpTestRequest.Create();
        var context = new HttpFunctionContext(http, "ListTemplates");

        await Middleware().Invoke(context, _ => Task.FromException(new InvalidOperationException(PrivateText)));

        var result = Assert.IsType<ObjectResult>(context.GetInvocationResult().Value);
        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal(StatusCodes.Status500InternalServerError, result.StatusCode);
        Assert.Equal("template_failed", problem.Extensions["code"]);
        Assert.Equal("Template operation failed", problem.Title);
        AssertSafeProblemResponse(result, problem, http);
    }

    [Fact]
    public async Task Invoke_Cancellation_PropagatesWithoutProblem()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var http = HttpTestRequest.Create();
        var context = new HttpFunctionContext(http, "ListTemplates");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Middleware().Invoke(context, _ => Task.FromCanceled(cancellation.Token)));

        Assert.Null(context.GetInvocationResult().Value);
    }

    [Fact]
    public async Task Invoke_NonHttpInvocation_PassesThrough()
    {
        var context = new HttpFunctionContext(null, "OtherFunction");
        var invoked = false;

        await Middleware().Invoke(context, _ =>
        {
            invoked = true;
            return Task.CompletedTask;
        });

        Assert.True(invoked);
    }

    [Fact]
    public async Task Invoke_MissingHttpContext_PropagatesFailure()
    {
        var context = new HttpFunctionContext(null, "ListTemplates");
        var failure = new InvalidOperationException(PrivateText);

        var observed = await Record.ExceptionAsync(() =>
            Middleware().Invoke(context, _ => Task.FromException(failure)));

        Assert.Same(failure, observed);
    }

    [Fact]
    public async Task Invoke_StartedResponse_PropagatesFailure()
    {
        var http = HttpTestRequest.Create();
        http.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());
        var context = new HttpFunctionContext(http, "ListTemplates");
        var failure = new InvalidOperationException(PrivateText);
        Assert.True(http.Response.HasStarted);

        var observed = await Record.ExceptionAsync(() =>
            Middleware().Invoke(context, _ => Task.FromException(failure)));

        Assert.Same(failure, observed);
        Assert.Null(context.GetInvocationResult().Value);
    }

    private static ApiExceptionMiddleware Middleware() =>
        new(NullLogger<ApiExceptionMiddleware>.Instance);

    private static void AssertSafeProblemResponse(ObjectResult result, ProblemDetails problem, HttpContext http)
    {
        Assert.Equal(result.StatusCode, problem.Status);
        Assert.Equal(http.TraceIdentifier, problem.Extensions["correlationId"]);
        Assert.Equal("application/problem+json", Assert.Single(result.ContentTypes));
        Assert.Equal("no-store", http.Response.Headers.CacheControl.ToString());
        Assert.DoesNotContain(PrivateText, JsonSerializer.Serialize(problem));
    }

    private sealed class StartedResponseFeature : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }
}
