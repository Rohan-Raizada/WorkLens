using WorkLens.Application.Employees;

namespace WorkLens.Application.Tests;

public class NewEmployeeInputTests
{
    /// <summary>The chosen office survives the input check.</summary>
    [Fact]
    public void Validate_KeepsTheChosenOffice()
    {
        var office = Guid.NewGuid();
        var input = new NewEmployeeInput(
            "Asha", "Rao", "asha@worklens.test", new DateOnly(2026, 1, 1), [Guid.NewGuid()], office);

        EmployeeRules.Validate(input, new DateOnly(2026, 12, 1)).OfficeId.ShouldBe(office);
    }
}
