using WorkLens.Domain.Entities;

namespace WorkLens.Domain.Tests;

public class SoftDeleteEntityTests
{
    [Fact]
    public void MarkDeleted_SetsDeletionTimestampAndActorOnlyOnce()
    {
        var office = new Office
        {
            Code = "JAIPUR",
            Name = "Jaipur Office",
            TimeZoneId = "Asia/Kolkata",
        };
        var firstActorId = Guid.CreateVersion7();
        var secondActorId = Guid.CreateVersion7();
        var firstDeletedUtc = new DateTime(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
        var secondDeletedUtc = firstDeletedUtc.AddHours(1);

        office.MarkDeleted(firstActorId, firstDeletedUtc);
        office.MarkDeleted(secondActorId, secondDeletedUtc);

        office.IsDeleted.ShouldBeTrue();
        office.DeletedByUserId.ShouldBe(firstActorId);
        office.DeletedUtc.ShouldBe(firstDeletedUtc);
    }

    [Fact]
    public void NewEntity_GeneratesNonEmptyVersion7Guid()
    {
        var office = new Office
        {
            Code = "REMOTE",
            Name = "Remote",
            TimeZoneId = "UTC",
        };

        office.Id.ShouldNotBe(Guid.Empty);
        office.Id.Version.ShouldBe(7);
    }
}
