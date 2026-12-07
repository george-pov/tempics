using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Xunit;

namespace TP.AzureFunctions.Test;

internal static class HttpTriggerAssert
{
    public static void Matches<TFunction>(string methodName, string httpMethod, string route)
    {
        var type = typeof(TFunction);
        var method = type.GetMethod(methodName);
        Assert.NotNull(method);
        Assert.Equal(type.Name, method.GetCustomAttribute<FunctionAttribute>()?.Name);

        var request = Assert.Single(method.GetParameters(), parameter => parameter.ParameterType == typeof(HttpRequest));
        var trigger = request.GetCustomAttribute<HttpTriggerAttribute>();
        Assert.NotNull(trigger);
        Assert.NotNull(trigger.Methods);
        Assert.Equal(httpMethod, Assert.Single(trigger.Methods), ignoreCase: true);
        Assert.Equal(route, trigger.Route);
        Assert.Equal(AuthorizationLevel.Anonymous, trigger.AuthLevel);
    }
}
