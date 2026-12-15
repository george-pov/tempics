using TP.AzureFunctions.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Templates;

public sealed class GetTemplatesTests
{
    [Fact]
    public void RunAsync_Trigger_UsesGetTemplatesRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<GetTemplates>(nameof(GetTemplates.RunAsync), "get", "templates");
}
