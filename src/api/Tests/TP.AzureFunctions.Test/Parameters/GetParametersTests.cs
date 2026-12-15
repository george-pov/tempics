using TP.AzureFunctions.Parameters;
using Xunit;

namespace TP.AzureFunctions.Test.Parameters;

public sealed class GetParametersTests
{
    [Fact]
    public void RunAsync_Trigger_UsesGetParametersRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<GetParameters>(
            nameof(GetParameters.RunAsync), "get", "templates/{templateId}/parameters");
}
