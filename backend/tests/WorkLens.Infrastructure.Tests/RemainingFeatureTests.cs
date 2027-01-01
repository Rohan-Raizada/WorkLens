using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Application.Security;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Email;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Settings;
using WorkLens.Infrastructure.Work;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

/// <summary>Work log limits, event logs, password reset and the mail outbox.</summary>
[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public sealed class RemainingFeatureTests(TestDatabase database) : IAsyncLifetime, IDisposable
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
        await TimeTrackingAdmin.StartAsync(_db, _admin);
    }

    public async Task DisposeAsync()
    {
        await TimeTrackingAdmin.StopAsync(_db, _admin);
        await _db.Set<WorkLog>().ExecuteDeleteAsync();
        await _db.Set<EventRegistration>().ExecuteDeleteAsync();
        await _db.Set<CompanyEvent>().ExecuteDeleteAsync();
        await _db.Set<EmailMessage>().ExecuteDeleteAsync();
        await _db.Set<PasswordResetToken>().ExecuteDeleteAsync();
        await _db.Set<Notification>().ExecuteDeleteAsync();
        await _scope.DisposeAsync();
    }

    public void Dispose()
    {
        _cache.Dispose();
    }

    [Fact]
    public async Task DailyLimit_GivenTheDayWouldPassIt_IsRefused()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        _db.Set<WorkLog>().Add(new WorkLog { EmployeeId = _admin, WorkDate = today, ActivityTypeId = Guid.NewGuid(), Minutes = 1400 });
        await _db.SaveChangesAsync();

        await Rules().EnsureFitsAsync(_admin, null, today, 40, default);
        var refused = await Should.ThrowAsync<DomainException>(() => Rules().EnsureFitsAsync(_admin, null, today, 41, default));

        refused.ErrorCode.ShouldBe(ErrorCodes.WorklogDailyLimit);
    }

    [Fact]
    public async Task EditWindow_GivenAnOlderDate_IsRefused()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        await Rules().EnsureEditableAsync(_admin, today.AddDays(-7), default);
        var refused = await Should.ThrowAsync<DomainException>(() => Rules().EnsureEditableAsync(_admin, today.AddDays(-8), default));

        refused.ErrorCode.ShouldBe(ErrorCodes.WorklogEditWindow);
    }

    [Fact]
    public async Task Attendance_GivenAnActivityType_CreatesAndRemovesTheLog()
    {
        var id = await EventAsync(mandatory: true);

        await Events().MarkAttendanceAsync(_admin, id, _admin, true);
        var logged = await _db.Set<WorkLog>().SingleAsync(log => log.EventId == id && log.EmployeeId == _admin);
        await Events().MarkAttendanceAsync(_admin, id, _admin, false);

        logged.Minutes.ShouldBe(90);
        logged.ProjectId.ShouldBeNull();
        (await _db.Set<WorkLog>().AnyAsync(log => log.EventId == id)).ShouldBeFalse();
    }

    [Fact]
    public async Task Attendance_GivenAnEventNotYetStarted_IsRefused()
    {
        var starts = DateTime.Now.AddDays(1);
        await Events().SaveAsync(_admin, null, new EventInput("Later", null, starts, starts.AddHours(1), null, null));
        var id = await _db.Set<CompanyEvent>().Select(entry => entry.Id).SingleAsync();

        var refused = await Should.ThrowAsync<DomainException>(() => Events().MarkAttendanceAsync(_admin, id, _admin, true));

        refused.ErrorCode.ShouldBe(ErrorCodes.InvalidState);
    }

    [Fact]
    public async Task Attendance_GivenSomeoneWhoIsNotAnOrganiser_AllowsOnlyTheirOwn()
    {
        var id = await EventAsync(mandatory: false);
        var other = Guid.NewGuid();

        var another = await Should.ThrowAsync<DomainException>(() => Events().MarkAttendanceAsync(other, id, _admin, true));
        var own = await Should.ThrowAsync<DomainException>(() => Events().MarkAttendanceAsync(other, id, other, true));

        another.ErrorCode.ShouldBe(ErrorCodes.Forbidden);
        own.ErrorCode.ShouldBe(ErrorCodes.ResourceNotFound);
    }

    [Fact]
    public async Task Cancel_GivenAttendedEvent_RemovesItsLogs()
    {
        var id = await EventAsync(mandatory: true);
        await Events().MarkAttendanceAsync(_admin, id, _admin, true);

        await Events().CancelAsync(_admin, id);

        (await _db.Set<WorkLog>().AnyAsync(log => log.EventId == id)).ShouldBeFalse();
    }

    [Fact]
    public async Task Mandatory_GivenAnEligiblePerson_EnrolsThemAndRefusesWithdrawal()
    {
        var id = await EventAsync(mandatory: true);

        var refused = await Should.ThrowAsync<DomainException>(() => Events().RegisterAsync(_admin, id, false));

        refused.ErrorCode.ShouldBe(ErrorCodes.EventMandatory);
    }

    [Fact]
    public async Task PasswordReset_GivenTheMailedLink_WorksOnlyOnce()
    {
        await Resets().RequestAsync(new ForgotPasswordRequest(TestDatabase.AdminEmail));
        var mail = await _db.Set<EmailMessage>().SingleAsync();
        var token = Uri.UnescapeDataString(mail.Body.Split("#token=")[1].Split('\n')[0]);
        var request = new ResetPasswordRequest(token, $"Zz9!{Guid.NewGuid():N}");

        await Resets().ResetAsync(request);
        await Resets().RequestAsync(new ForgotPasswordRequest(TestDatabase.AdminEmail.ToUpperInvariant()));
        var again = await Should.ThrowAsync<DomainException>(() => Resets().ResetAsync(request));

        again.ErrorCode.ShouldBe(ErrorCodes.AuthResetLinkInvalid);
    }

    [Fact]
    public async Task PasswordReset_GivenAnUnknownAddress_SendsNothing()
    {
        await Resets().RequestAsync(new ForgotPasswordRequest("nobody@worklens.test"));

        (await _db.Set<EmailMessage>().AnyAsync()).ShouldBeFalse();
    }

    [Fact]
    public async Task Outbox_GivenAFailedSend_KeepsTheMailForLater()
    {
        var outbox = Outbox();
        outbox.Add("someone@worklens.test", "Subject", "Body");
        await _db.SaveChangesAsync();

        await outbox.SendDueAsync((_, _) => throw new InvalidOperationException("server down"));

        var mail = await _db.Set<EmailMessage>().SingleAsync();
        mail.SentUtc.ShouldBeNull();
        mail.Attempts.ShouldBe(1);
        mail.NextAttemptUtc.ShouldBeGreaterThan(mail.CreatedUtc);
    }

    [Fact]
    public async Task Reminder_GivenAnUnloggedDay_IsSentOnce()
    {
        var reminders = new ReminderService(_db, new WorkingDays(_db, new WorkLens.Infrastructure.Calendar.WeekOffService(_db, Access(), TimeProvider.System)), Settings(), TimeProvider.System);
        await _db.Employees.Where(person => person.Id == _admin).ExecuteUpdateAsync(set => set.SetProperty(person => person.JoinDate, new DateOnly(2020, 1, 1)));

        await reminders.RemindMissingLogsAsync();
        await reminders.RemindMissingLogsAsync();

        (await _db.Set<Notification>().CountAsync(entry => entry.EmployeeId == _admin)).ShouldBe(1);
    }

    private async Task<Guid> EventAsync(bool mandatory)
    {
        var activity = await _db.ActivityTypes.Where(type => type.IsActive).Select(type => (Guid?)type.Id).FirstOrDefaultAsync();
        if (activity is null)
        {
            var type = new ActivityType { Code = "EVTTEST", Name = "Event test", Bucket = default };
            _db.ActivityTypes.Add(type);
            await _db.SaveChangesAsync();
            activity = type.Id;
        }

        var starts = DateTime.Today;
        await Events().SaveAsync(_admin, null, new EventInput("All hands", null, starts, starts.AddMinutes(90), null, null, Mandatory: mandatory, ActivityTypeId: activity));
        return await _db.Set<CompanyEvent>().Select(entry => entry.Id).SingleAsync();
    }

    private AccountAccess Access() => new(_db, new PermissionLookup(_db, _cache, Options.Create(new AuthOptions())), TimeProvider.System);

    private SettingsService Settings() => new(_db, Access());

    private WorkLogRules Rules() => new(_db, Settings(), TimeProvider.System);

    private EventService Events() =>
        new(_db, Access(), Rules(), new PermissionLookup(_db, _cache, Options.Create(new AuthOptions())), TimeProvider.System);

    private EmailOutbox Outbox() => new(_db, Options.Create(new EmailOptions()), TimeProvider.System);

    private PasswordResetService Resets() =>
        new(_db, Outbox(), _scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), Settings(), Options.Create(new EmailOptions()), TimeProvider.System);
}
