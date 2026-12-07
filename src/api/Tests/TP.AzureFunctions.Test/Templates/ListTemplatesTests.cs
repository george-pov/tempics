using TP.AzureFunctions.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Templates;

public sealed class ListTemplatesTests
{
    [Fact]
    public void RunAsync_Trigger_UsesGetTemplatesRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<ListTemplates>(nameof(ListTemplates.RunAsync), "get", "templates");
}
