using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkLens.Api.Authentication;

namespace WorkLens.Api.Tests;

public class SigningKeyTests
{
    [Theory]
    [InlineData("")]
    [InlineData("too-short")]
    public void Startup_OutsideDevelopment_RefusesAMissingOrShortKey(string key)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal) { ["Auth:Jwt:SigningKey"] = key })
            .Build();

        Should.Throw<InvalidOperationException>(
            () => new ServiceCollection().AddWorkLensAuthentication(configuration, allowTemporaryKey: false));
    }
}
