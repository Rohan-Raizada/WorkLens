using System.Reflection;
using WorkLens.Shared;

namespace WorkLens.Shared.Tests;

public class ErrorCatalogTests
{
    /// <summary>
    /// PLT-S17 (Platform — Error Handling): Every error code constant must be registered in
    /// ErrorCatalog with an HTTP status and a matching frontend message key (errors.&lt;CODE&gt;).
    /// </summary>
    [Fact]
    [Trait("Scenario", "PLT-S17")]
    public void ErrorCatalog_ContainsEveryErrorCodeWithStatusAndMessageKey()
    {
        var errorCodeConstants = typeof(ErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();

        errorCodeConstants.ShouldNotBeEmpty();

        foreach (var errorCode in errorCodeConstants)
        {
            var catalogEntry = ErrorCatalog.Resolve(errorCode);

            catalogEntry.Code.ShouldBe(errorCode);
            catalogEntry.HttpStatus.ShouldBeInRange(400, 599);
            catalogEntry.Title.ShouldNotBeNullOrWhiteSpace();
            catalogEntry.TypeSlug.ShouldNotBeNullOrWhiteSpace();
            catalogEntry.Detail.ShouldNotBeNullOrWhiteSpace();
            catalogEntry.MessageKey.ShouldBe($"errors.{errorCode}");
        }
    }

    [Fact]
    public void Resolve_WithUnknownCode_FallsBackToInternalError()
    {
        var entry = ErrorCatalog.Resolve("DOES_NOT_EXIST");

        entry.Code.ShouldBe(ErrorCodes.InternalError);
        entry.HttpStatus.ShouldBe(500);
    }
}
