using WorkLens.Application.Roles;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class RoleRulesTests
{
    /// <summary>EMP-S113: a role name has from 3 to 50 characters.</summary>
    [Theory]
    [Trait("Scenario", "EMP-S113")]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Validate_ChecksTheNameLength(int length, bool isValid)
    {
        var input = new RoleInput(new string('a', length), string.Empty, [PermissionCatalog.TasksView]);

        var failure = Record.Exception(() => RoleRules.Validate(input));

        (failure is null).ShouldBe(isValid);
    }

    /// <summary>EMP-S114: a role must carry at least one permission.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S114")]
    public void Validate_GivenNoPermissions_IsRefused()
    {
        Should.Throw<DomainException>(() => RoleRules.Validate(new("Team Lead", string.Empty, [])))
            .ErrorCode.ShouldBe(ErrorCodes.RolePermissionsRequired);
    }

    /// <summary>EMP-S115: an unknown permission code is refused and named.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S115")]
    public void Validate_GivenUnknownPermission_NamesIt()
    {
        var failure = Should.Throw<DomainException>(
            () => RoleRules.Validate(new("Team Lead", string.Empty, ["tasks.fly"])));

        failure.ErrorCode.ShouldBe(ErrorCodes.RolePermissionInvalid);
        failure.FieldErrors![RoleRules.PermissionsField].Single().Code.ShouldBe("tasks.fly");
    }

    /// <summary>EMP-S116: a permission cannot be granted without the one it depends on.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S116")]
    public void Validate_GivenMissingDependency_ListsIt()
    {
        var failure = Should.Throw<DomainException>(
            () => RoleRules.Validate(new("Team Lead", string.Empty, [PermissionCatalog.ProjectsManage])));

        failure.ErrorCode.ShouldBe(ErrorCodes.RolePermissionDependencyMissing);
        failure.FieldErrors![RoleRules.PermissionsField].Single().Code.ShouldBe(PermissionCatalog.ProjectsView);
    }

    [Fact]
    public void StarterRoles_AreAllValid()
    {
        foreach (var starter in StarterRoles.All)
        {
            RoleRules.Validate(new(starter.Name, starter.Description, starter.PermissionCodes));
        }
    }
}
