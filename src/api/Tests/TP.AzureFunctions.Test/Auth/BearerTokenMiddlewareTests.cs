using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TP.AzureFunctions.Auth;
using Xunit;

namespace TP.AzureFunctions.Test.Auth;

public sealed class BearerTokenMiddlewareTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Invoke_AuthenticationFails_ReturnsBearerChallenge(bool hasFailure)
    {
        var result = hasFailure ? AuthenticateResult.Fail("Rejected") : AuthenticateResult.NoResult();
        var http = await InvokeAsync(result, _ => throw new InvalidOperationException("Unexpected invocation."));

        Assert.Equal(StatusCodes.Status401Unauthorized, http.Response.StatusCode);
        Assert.Equal("Bearer", http.Response.Headers.WWWAuthenticate.ToString());
        Assert.Equal("no-store", http.Response.Headers.CacheControl.ToString());
        Assert.Equal(0, http.Response.Body.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Other.Scope")]
    [InlineData("images.render")]
    public async Task Invoke_WithoutRenderScope_ReturnsForbidden(string? scope)
    {
        var principal = Principal(scope);
        var http = await InvokeAsync(Authenticated(principal),
            _ => throw new InvalidOperationException("Unexpected invocation."));

        Assert.Equal(StatusCodes.Status403Forbidden, http.Response.StatusCode);
        Assert.Same(principal, http.User);
        Assert.Equal("no-store", http.Response.Headers.CacheControl.ToString());
        Assert.Equal(0, http.Response.Body.Length);
    }

    [Theory]
    [InlineData("Images.Render")]
    [InlineData("Other.Scope  Images.Render")]
    public async Task Invoke_WithRenderScope_EstablishesCaller(string scope)
    {
        var principal = Principal(scope);
        var next = new Mock<Func<FunctionContext, Task>>();
        next.Setup(invoke => invoke(It.IsAny<FunctionContext>())).Returns(Task.CompletedTask);

        var http = await InvokeAsync(Authenticated(principal), next.Object);

        Assert.Same(principal, http.User);
        Assert.Equal(StatusCodes.Status200OK, http.Response.StatusCode);
        Assert.Equal("no-store", http.Response.Headers.CacheControl.ToString());
        next.Verify(invoke => invoke(It.IsAny<FunctionContext>()), Times.Once);
    }

    private static async Task<DefaultHttpContext> InvokeAsync(
        AuthenticateResult result, Func<FunctionContext, Task> next)
    {
        var http = new DefaultHttpContext();
        http.Response.Body = new MemoryStream();
        var authentication = new Mock<IAuthenticationService>(MockBehavior.Strict);
        authentication.Setup(service => service.AuthenticateAsync(http, JwtBearerDefaults.AuthenticationScheme))
            .ReturnsAsync(result);
        using var services = new ServiceCollection()
            .AddSingleton(authentication.Object)
            .BuildServiceProvider();
        http.RequestServices = services;
        var context = new Mock<FunctionContext>();
        context.SetupGet(value => value.Items).Returns(
            new Dictionary<object, object> { ["HttpRequestContext"] = http });

        await new BearerTokenMiddleware().Invoke(context.Object, invocation => next(invocation));
        return http;
    }

    private static AuthenticateResult Authenticated(ClaimsPrincipal principal) =>
        AuthenticateResult.Success(new AuthenticationTicket(principal, JwtBearerDefaults.AuthenticationScheme));

    private static ClaimsPrincipal Principal(string? scope) =>
        new(new ClaimsIdentity(scope is null ? [] : [new Claim("scp", scope)], "fixture"));
}
