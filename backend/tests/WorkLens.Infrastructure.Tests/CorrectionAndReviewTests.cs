using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Calendar;
using WorkLens.Infrastructure.Email;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Work;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

/// <summary>Correction requests, review pack access and the mail backlog.</summary>
[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public sealed class CorrectionAndReviewTests(TestDatabase database) : IAsyncLifetime, IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private AsyncServiceScope _scope;
    private WorkLensDbContext _db = null!;
    private Guid _admin;

    public async Task InitializeAsync()
    {
        _scope = database.CreateScope();
        _db = _scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        _admin = await _db.Employees.Where(person => person.Email == TestDatabase.AdminEmail).Select(person => person.Id).SingleAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.Set<TimesheetCorrection>().ExecuteDeleteAsync();
        await _db.Set<Timesheet>().ExecuteDeleteAsync();
        await _db.Set<EmailMessage>().ExecuteDeleteAsync();
        await _db.Set<Notification>().ExecuteDeleteAsync();
        await _scope.DisposeAsync();
    }

    public void Dispose()
    {
        _cache.Dispose();
    }

    [Fact]
    public async Task Request_GivenAnApprovedWeek_IsAcceptedOnce()
    {
        var sheet = await SheetAsync("APPROVED");
        var input = new CorrectionInput("Logged on the wrong day", "Move Tuesday to Wednesday");

        await Corrections().RequestAsync(_admin, sheet, input);
        var again = await Should.ThrowAsync<DomainException>(() => Corrections().RequestAsync(_admin, sheet, input));

        again.ErrorCode.ShouldBe(ErrorCodes.InvalidState);
        (await Corrections().ListAsync(_admin, false)).ShouldHaveSingleItem().Status.ShouldBe("PENDING");
    }

    [Fact]
    public async Task Request_GivenAWeekNotApproved_IsRefused()
    {
        var sheet = await SheetAsync("SUBMITTED");

        var refused = await Should.ThrowAsync<DomainException>(
            () => Corrections().RequestAsync(_admin, sheet, new CorrectionInput("Logged on the wrong day", "Move Tuesday to Wednesday")));

        refused.ErrorCode.ShouldBe(ErrorCodes.InvalidState);
    }

    [Fact]
    public async Task Outbox_GivenAnOldNotification_DoesNotMailIt()
    {
        _db.Set<Notification>().Add(new Notification { EmployeeId = _admin, Title = "Old news", Link = "/" });
        await _db.SaveChangesAsync();
        await _db.Set<Notification>().ExecuteUpdateAsync(set => set.SetProperty(entry => entry.CreatedUtc, DateTime.UtcNow.AddDays(-3)));

        await new EmailOutbox(_db, Options.Create(new EmailOptions()), TimeProvider.System).QueueNotificationsAsync();

        (await _db.Set<EmailMessage>().AnyAsync()).ShouldBeFalse();
        (await _db.Set<Notification>().AsNoTracking().SingleAsync()).EmailedUtc.ShouldNotBeNull();
    }

    private async Task<Guid> SheetAsync(string status)
    {
        var sheet = new Timesheet { EmployeeId = _admin, WeekStart = new DateOnly(2026, 1, 5), Status = status };
        _db.Set<Timesheet>().Add(sheet);
        await _db.SaveChangesAsync();
        return sheet.Id;
    }

    private CorrectionService Corrections()
    {
        var access = new AccountAccess(_db, new PermissionLookup(_db, _cache, Options.Create(new AuthOptions())), TimeProvider.System);
        var scope = new EmployeeScope(_db, new PermissionLookup(_db, _cache, Options.Create(new AuthOptions())));
        var days = new WorkingDays(_db, new WeekOffService(_db, access, TimeProvider.System));
        return new CorrectionService(_db, scope, new TimesheetService(_db, scope, days, TimeProvider.System));
    }
}
