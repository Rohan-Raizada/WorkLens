using WorkLens.Application.Teams;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class TeamRulesTests
{
    /// <summary>EMP-S65: a team name has 2 to 80 characters.</summary>
    [Theory]
    [Trait("Scenario", "EMP-S65")]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(80, true)]
    [InlineData(81, false)]
    public void Validate_ChecksTheNameLength(int length, bool isValid)
    {
        var input = new TeamInput(new string('a', length), null, null, null);

        var failure = Record.Exception(() => TeamRules.Validate(input));

        (failure is null).ShouldBe(isValid);
    }

    /// <summary>EMP-S67: at most 100 employees are added at once.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S67")]
    public void ValidateMembers_AllowsOneHundred()
    {
        static MembersInput Of(int count) => new([.. Enumerable.Range(0, count).Select(_ => Guid.NewGuid())]);

        TeamRules.ValidateMembers(Of(100)).Count.ShouldBe(100);
        Should.Throw<DomainException>(() => TeamRules.ValidateMembers(Of(101)))
            .ErrorCode.ShouldBe(ErrorCodes.ValidationFailed);
    }
}
