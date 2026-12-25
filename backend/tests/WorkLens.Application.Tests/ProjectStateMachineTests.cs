using WorkLens.Application.Projects;
using WorkLens.Domain.Entities;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class ProjectStateMachineTests
{
    private static readonly (ProjectStatus From, ProjectStatus To)[] Allowed =
    [
        (ProjectStatus.Planned, ProjectStatus.Active),
        (ProjectStatus.Planned, ProjectStatus.Archived),
        (ProjectStatus.Active, ProjectStatus.OnHold),
        (ProjectStatus.Active, ProjectStatus.Completed),
        (ProjectStatus.OnHold, ProjectStatus.Active),
        (ProjectStatus.OnHold, ProjectStatus.Completed),
        (ProjectStatus.OnHold, ProjectStatus.Archived),
        (ProjectStatus.Completed, ProjectStatus.Active),
        (ProjectStatus.Completed, ProjectStatus.Archived),
    ];

    /// <summary>PRJ-S48: only the nine moves in the lifecycle are possible.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S48")]
    public void Targets_ListExactlyTheAllowedMoves()
    {
        var moves = Enum.GetValues<ProjectStatus>()
            .SelectMany(from => ProjectStateMachine.TargetsFrom(from).Select(to => (from, to)));

        moves.ShouldBe(Allowed, ignoreOrder: true);
    }

    /// <summary>PRJ-S59: asking for the status a project already has is refused.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S59")]
    public void Ensure_GivenTheSameStatus_IsRefused()
    {
        var failure = Should.Throw<DomainException>(
            () => ProjectStateMachine.Ensure(ProjectStatus.Active, ProjectStatus.Active, null));

        failure.ErrorCode.ShouldBe(ErrorCodes.PrjInvalidTransition);
    }

    /// <summary>PRJ-S52: reopening a completed project needs a reason of up to 500 characters.</summary>
    [Theory]
    [Trait("Scenario", "PRJ-S52")]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(500, true)]
    [InlineData(501, false)]
    public void Ensure_WhenReopening_ChecksTheReason(int length, bool isValid)
    {
        var reason = new string('r', length);
        void Reopen() => ProjectStateMachine.Ensure(ProjectStatus.Completed, ProjectStatus.Active, reason);

        if (isValid)
        {
            Should.NotThrow(Reopen);
        }
        else
        {
            Should.Throw<DomainException>(Reopen);
        }
    }
}
