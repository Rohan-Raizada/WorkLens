using WorkLens.Domain.Constants;

namespace WorkLens.Domain.Tests;

public class PermissionCatalogTests
{
    [Fact]
    public void PermissionCatalog_ContainsOnlyUniqueNonEmptyCodes()
    {
        var allDefinitions = PermissionCatalog.All;

        allDefinitions.ShouldNotBeEmpty();
        allDefinitions.Select(definition => definition.Code).Distinct(StringComparer.Ordinal).Count()
            .ShouldBe(allDefinitions.Count);

        foreach (var definition in allDefinitions)
        {
            definition.Code.ShouldNotBeNullOrWhiteSpace();
            definition.GroupName.ShouldNotBeNullOrWhiteSpace();
            definition.Description.ShouldNotBeNullOrWhiteSpace();
        }
    }
}
