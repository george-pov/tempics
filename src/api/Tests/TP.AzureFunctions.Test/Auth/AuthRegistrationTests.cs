using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TP.AzureFunctions.Auth;
using Xunit;

namespace TP.AzureFunctions.Test.Auth;

public sealed class AuthRegistrationTests
{
    [Theory]
    [InlineData("Instance", "http://issuer.example.test/")]
    [InlineData("TenantId", "common")]
    [InlineData("ClientId", "")]
    [InlineData("Issuer", "")]
    public void AddApiAuth_InvalidSettings_FailsStartup(string setting, string value)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:Instance"] = "https://fixture.ciamlogin.com/",
                ["Auth:TenantId"] = "11111111-1111-1111-1111-111111111111",
                ["Auth:ClientId"] = "22222222-2222-2222-2222-222222222222",
                ["Auth:Issuer"] = "https://fixture.ciamlogin.com/v2.0",
                ["Auth:" + setting] = value
            }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApiAuth(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IStartupValidator>().Validate());
    }
}
