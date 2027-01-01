namespace WorkLens.Infrastructure.Tests;

public sealed class AppClockTests
{
    [Fact]
    public void GetLocalNow_GivenTheApplicationZone_UsesItsOffsetWhateverTheServerZone()
    {
        var clock = new AppClock(TimeZoneInfo.FindSystemTimeZoneById(AppClock.DefaultZoneId));

        clock.GetLocalNow().Offset.ShouldBe(new TimeSpan(5, 30, 0));
    }
}
