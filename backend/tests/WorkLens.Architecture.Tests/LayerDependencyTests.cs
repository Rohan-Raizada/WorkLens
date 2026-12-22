using System.Reflection;
using NetArchTest.Rules;

namespace WorkLens.Architecture.Tests;

public class LayerDependencyTests
{
    private const string Shared = "WorkLens.Shared";
    private const string Domain = "WorkLens.Domain";
    private const string Application = "WorkLens.Application";
    private const string Infrastructure = "WorkLens.Infrastructure";
    private const string Api = "WorkLens.Api";

    [Theory]
    [InlineData(Shared, new[] { Domain, Application, Infrastructure, Api })]
    [InlineData(Domain, new[] { Application, Infrastructure, Api })]
    [InlineData(Application, new[] { Infrastructure, Api })]
    [InlineData(Infrastructure, new[] { Api })]
    public void Layer_DoesNotDependOnOuterLayers(string layer, string[] forbidden)
    {
        var result = Types.InAssembly(Assembly.Load(layer))
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Domain_DoesNotDependOnFrameworks()
    {
        var result = Types.InAssembly(Assembly.Load(Domain))
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
