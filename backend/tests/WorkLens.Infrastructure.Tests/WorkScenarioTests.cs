using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Calendar;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Projects;
using WorkLens.Infrastructure.Settings;
using WorkLens.Infrastructure.Work;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

/// <summary>Work log, timesheet and leave scenarios.</summary>
[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public sealed class WorkScenarioTests(TestDatabase database) : IAsyncLifetime, IDisposable
{
    private const string Email = "scenario.person@worklens.test";
    private static readonly DateOnly PastMonday = new(2026, 3, 2);
    private static readonly DateOnly Friday = new(2031, 3, 7);

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private AsyncServiceScope _scope;
    private WorkLensDbContext _db = null!;
    private Guid _admin;
    private Guid _person;
    private Guid _project;
    private Guid _activity;

    public async Task InitializeAsync()
    {
        _scope = database.CreateScope();
        _db = _scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        await CleanAsync();
        _admin = await _db.Employees.Where(person => person.Email == TestDatabase.AdminEmail).Select(person => person.Id).SingleAsync();
        await TimeTrackingAdmin.StartAsync(_db, _admin);
        var person = new Employee { EmployeeCode = "SCN1", Email = Email, DisplayName = "Scenario Person", PasswordHash = "x", JoinDate = new DateOnly(2020, 1, 1) };
        var project = new Project { Code = "SCN", Name = "Scenarios", Type = default, OwnerId = _admin, StartDate = new DateOnly(2020, 1, 1) };
        var activity = new ActivityType { Code = "SCNWORK", Name = "Scenario work", Bucket = default };
        _db.Employees.Add(person);
        _db.Projects.Add(project);
        _db.ActivityTypes.Add(activity);
        await _db.SaveChangesAsync();
        (_person, _project, _activity) = (person.Id, project.Id, activity.Id);
    }

    public async Task DisposeAsync()
    {
        await TimeTrackingAdmin.StopAsync(_db, _admin);
        await CleanAsync();
        await _scope.DisposeAsync();
    }

    public void Dispose()
    {
        _cache.Dispose();
    }

    [Fact]
    [Trait("Scenario", "LOG-S06")]
    public async Task Log_GivenADayAtTheCap_AcceptsUpToItAndNoMore()
    {
        await SaveLogAsync(null, Today(), 1380);

        var refused = await Should.ThrowAsync<DomainException>(() => SaveLogAsync(null, Today(), 65));
        await SaveLogAsync(null, Today(), 60);

        refused.ErrorCode.ShouldBe(ErrorCodes.WorklogDailyLimit);
        (await LoggedAsync()).ShouldBe(1440);
    }

    [Fact]
    [Trait("Scenario", "LOG-S33")]
    public async Task Edit_GivenTheDayWouldPassTheCap_LeavesTheOldRow()
    {
        await SaveLogAsync(null, Today(), 1380);
        await SaveLogAsync(null, Today(), 30);
        var small = await _db.Set<WorkLog>().Where(log => log.Minutes == 30).Select(log => log.Id).SingleAsync();

        var refused = await Should.ThrowAsync<DomainException>(() => SaveLogAsync(small, Today(), 65));

        refused.ErrorCode.ShouldBe(ErrorCodes.WorklogDailyLimit);
        _db.ChangeTracker.Clear();
        (await LoggedAsync()).ShouldBe(1410);
    }

    [Fact]
    public async Task Log_GivenTomorrow_IsRefused()
    {
        var refused = await Should.ThrowAsync<DomainException>(() => SaveLogAsync(null, Today().AddDays(1), 60));

        refused.ErrorCode.ShouldBe(ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task Log_GivenAnApprovedWeek_CannotBeAddedOrDeleted()
    {
        await SaveLogAsync(null, Today(), 60);
        var log = await _db.Set<WorkLog>().Select(entry => entry.Id).SingleAsync();
        await SheetAsync(_admin, Monday(Today()), "APPROVED");

        var add = await Should.ThrowAsync<DomainException>(() => SaveLogAsync(null, Today(), 60));
        var delete = await Should.ThrowAsync<DomainException>(() => Logs().DeleteAsync(_admin, log));

        add.ErrorCode.ShouldBe(ErrorCodes.TimesheetLocked);
        delete.ErrorCode.ShouldBe(ErrorCodes.TimesheetLocked);
    }

    [Fact]
    public async Task Log_GivenSomebodyElsesEntry_CannotBeDeleted()
    {
        await SaveLogAsync(null, Today(), 60);
        var log = await _db.Set<WorkLog>().Select(entry => entry.Id).SingleAsync();

        var refused = await Should.ThrowAsync<DomainException>(() => Logs().DeleteAsync(_person, log));

        refused.ErrorCode.ShouldBe(ErrorCodes.ResourceNotFound);
    }

    [Fact]
    public async Task Timesheet_GivenSubmittedTwice_IsRefused()
    {
        await LoggedDayAsync();
        await Timesheets().SubmitAsync(_person, PastMonday);

        var refused = await Should.ThrowAsync<DomainException>(() => Timesheets().SubmitAsync(_person, PastMonday));

        refused.ErrorCode.ShouldBe(ErrorCodes.InvalidState);
    }

    [Fact]
    public async Task Timesheet_GivenAReturnWithoutAComment_IsRefused()
    {
        var sheet = await SheetAsync(_person, PastMonday, "SUBMITTED");

        var refused = await Should.ThrowAsync<DomainException>(() => Timesheets().DecideAsync(_admin, sheet, new DecisionInput(false, null)));

        refused.ErrorCode.ShouldBe(ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task Timesheet_GivenTheOwnSheet_CannotBeApproved()
    {
        var sheet = await SheetAsync(_admin, PastMonday, "SUBMITTED");

        var refused = await Should.ThrowAsync<DomainException>(() => Timesheets().DecideAsync(_admin, sheet, new DecisionInput(true, null)));

        refused.ErrorCode.ShouldBe(ErrorCodes.ResourceNotFound);
    }

    [Fact]
    public async Task Timesheet_GivenAnApprovedWeek_CanBeUnlockedOnce()
    {
        var sheet = await SheetAsync(_person, PastMonday, "APPROVED");

        await Timesheets().UnlockAsync(_admin, sheet, new TextInput("Fix a wrong day"));
        var again = await Should.ThrowAsync<DomainException>(() => Timesheets().UnlockAsync(_admin, sheet, new TextInput("Fix a wrong day")));

        again.ErrorCode.ShouldBe(ErrorCodes.InvalidState);
    }

    [Fact]
    [Trait("Scenario", "TMS-S11")]
    public async Task Timesheet_GivenAWholeWeekOnLeave_SubmitsWithNoLogs()
    {
        await LeaveRowAsync(PastMonday, PastMonday.AddDays(4), "APPROVED", LeaveBehavior.Standard);

        await Timesheets().SubmitAsync(_person, PastMonday);

        (await Timesheets().WeekAsync(_person, PastMonday)).Status.ShouldBe("SUBMITTED");
    }

    [Fact]
    public async Task Timesheet_GivenAWorkingWeekWithNoLogs_IsRefused()
    {
        var refused = await Should.ThrowAsync<DomainException>(() => Timesheets().SubmitAsync(_person, PastMonday));

        refused.ErrorCode.ShouldBe(ErrorCodes.ValidationFailed);
    }

    [Fact]
    [Trait("Scenario", "TMS-S54")]
    public async Task Correction_GivenAnApprovedWeek_IsPendingAndTellsTheManager()
    {
        _db.EmployeeManagerAssignments.Add(new EmployeeManagerAssignment { EmployeeId = _person, ManagerId = _admin, EffectiveFrom = new DateOnly(2020, 1, 1) });
        var sheet = await SheetAsync(_person, Monday(Today().AddDays(-10)), "APPROVED");
        var corrections = new CorrectionService(_db, Scope(), Timesheets());

        await corrections.RequestAsync(_person, sheet, new CorrectionInput("Logged on the wrong day", "Move Tuesday to Wednesday"));

        (await corrections.ListAsync(_person, false)).ShouldHaveSingleItem().Status.ShouldBe("PENDING");
        (await _db.Set<Notification>().CountAsync(entry => entry.EmployeeId == _admin)).ShouldBe(1);
    }

    [Fact]
    [Trait("Scenario", "LVE-S15")]
    public async Task Leave_GivenAWeekendInTheRange_CountsWorkingDaysOnly()
    {
        var type = await TypeAsync(LeaveBehavior.Standard);

        await Leave().ApplyAsync(_person, new LeaveInput(type, Friday, Friday.AddDays(3), false, null));

        (await _db.Set<LeaveRequest>().SingleAsync()).Days.ShouldBe(2m);
    }

    [Fact]
    [Trait("Scenario", "LVE-S20")]
    public async Task Leave_GivenAnOverlappingPendingRequest_IsRefused()
    {
        var type = await TypeAsync(LeaveBehavior.Standard);
        await Leave().ApplyAsync(_person, new LeaveInput(type, Friday, Friday, false, null));

        var refused = await Should.ThrowAsync<DomainException>(() => Leave().ApplyAsync(_person, new LeaveInput(type, Friday, Friday, false, null)));

        refused.ErrorCode.ShouldBe(ErrorCodes.LeaveOverlap);
    }

    [Fact]
    [Trait("Scenario", "LVE-S16")]
    public async Task Leave_GivenAHolidayInTheRange_DoesNotCountIt()
    {
        await OfficeAsync("SCNA", new DateOnly(2031, 3, 4));
        var type = await TypeAsync(LeaveBehavior.Standard);

        await Leave().ApplyAsync(_person, new LeaveInput(type, new DateOnly(2031, 3, 3), new DateOnly(2031, 3, 5), false, null));

        (await _db.Set<LeaveRequest>().SingleAsync()).Days.ShouldBe(2m);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 240)]
    [Trait("Scenario", "LVE-S35")]
    public async Task Leave_GivenApproval_LowersTheExpectedHours(bool halfDay, int expected)
    {
        var type = await TypeAsync(LeaveBehavior.Standard);
        await Leave().ApplyAsync(_person, new LeaveInput(type, Friday, Friday, halfDay, null));
        var request = await _db.Set<LeaveRequest>().Select(entry => entry.Id).SingleAsync();

        await Leave().DecideAsync(_admin, request, new DecisionInput(true, null));

        (await ExpectedAsync(Friday, Friday)).ShouldBe([expected]);
    }

    [Fact]
    [Trait("Scenario", "LVE-S65")]
    public async Task ExpectedHours_GivenLeaveThatIsNotTimeOff_AreUnchanged()
    {
        await LeaveRowAsync(Friday, Friday, "PENDING", LeaveBehavior.Standard);
        await LeaveRowAsync(Friday.AddDays(3), Friday.AddDays(3), "REJECTED", LeaveBehavior.Standard);
        await LeaveRowAsync(Friday.AddDays(4), Friday.AddDays(4), "CANCELLED", LeaveBehavior.Standard);
        await LeaveRowAsync(Friday.AddDays(5), Friday.AddDays(5), "APPROVED", LeaveBehavior.Informational);

        (await ExpectedAsync(Friday, Friday.AddDays(5))).ShouldBe([480, 0, 0, 480, 480, 480]);
    }

    [Fact]
    [Trait("Scenario", "LVE-S76")]
    public async Task ExpectedHours_GivenAHolidayAtTheYearBoundary_AreRightPerDate()
    {
        await OfficeAsync("SCNA", new DateOnly(2027, 1, 1));

        (await ExpectedAsync(new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 3))).ShouldBe([480, 480, 480, 480, 0, 0, 0]);
    }

    [Fact]
    [Trait("Scenario", "LVE-S70")]
    public async Task ExpectedHours_GivenAHolidayInOneOffice_DoNotAffectTheOther()
    {
        await OfficeAsync("SCNA", Friday);
        (await ExpectedAsync(Friday, Friday)).ShouldBe([0]);

        await OfficeAsync("SCNB", null);

        (await ExpectedAsync(Friday, Friday)).ShouldBe([480]);
    }

    [Fact]
    [Trait("Scenario", "LOG-S13")]
    public async Task Log_GivenApprovedLeave_IsRefusedEvenWithAReason()
    {
        var type = await TypeAsync(LeaveBehavior.Standard);
        _db.Set<LeaveRequest>().Add(new LeaveRequest { EmployeeId = _admin, LeaveTypeId = type, FromDate = Today(), ToDate = Today(), Days = 1, Status = "APPROVED" });
        await _db.SaveChangesAsync();

        var refused = await Should.ThrowAsync<DomainException>(() => SaveLogAsync(null, Today(), 60));

        refused.ErrorCode.ShouldBe(ErrorCodes.WorklogOnLeaveDay);
    }

    [Fact]
    public async Task Log_GivenADayOff_NeedsAReason()
    {
        var saturday = LatestOn(DayOfWeek.Saturday);

        var refused = await Should.ThrowAsync<DomainException>(
            () => Logs().SaveAsync(_admin, null, new WorkLogInput(_project, null, _activity, saturday, 60, null)));
        await Logs().SaveAsync(_admin, null, new WorkLogInput(_project, null, _activity, saturday, 60, null, "Release"));

        refused.ErrorCode.ShouldBe(ErrorCodes.WorklogNonWorkingDay);
        (await _db.Set<WorkLog>().SingleAsync()).HolidayReason.ShouldBe("Release");
    }

    [Fact]
    [Trait("Scenario", "LOG-S15")]
    public async Task Log_GivenAReasonOnAWorkingDay_IsRefused()
    {
        var friday = LatestOn(DayOfWeek.Friday);

        var refused = await Should.ThrowAsync<DomainException>(
            () => Logs().SaveAsync(_admin, null, new WorkLogInput(_project, null, _activity, friday, 60, null, "Release")));

        refused.ErrorCode.ShouldBe(ErrorCodes.WorklogHolidayFlagInvalid);
    }

    [Theory]
    [InlineData("SUBMITTED")]
    [InlineData("APPROVED")]
    [Trait("Scenario", "LVE-S38")]
    public async Task Leave_GivenALockedWeek_CanOnlyBeRejected(string status)
    {
        var request = await PendingAsync(PastMonday, halfDay: false);
        await SheetAsync(_person, PastMonday, status);

        var refused = await Should.ThrowAsync<DomainException>(() => Leave().DecideAsync(_admin, request, new DecisionInput(true, null)));
        await Leave().DecideAsync(_admin, request, new DecisionInput(false, "Week is closed"));

        refused.ErrorCode.ShouldBe(ErrorCodes.LeavePeriodLocked);
    }

    [Fact]
    [Trait("Scenario", "TMS-S40")]
    public async Task Leave_GivenAnApprovedWeek_CannotBeAppliedFor()
    {
        await SheetAsync(_person, PastMonday, "APPROVED");
        var type = await TypeAsync(LeaveBehavior.Standard);

        var refused = await Should.ThrowAsync<DomainException>(() => Leave().ApplyAsync(_person, new LeaveInput(type, PastMonday, PastMonday, false, null)));

        refused.ErrorCode.ShouldBe(ErrorCodes.LeavePeriodLocked);
    }

    [Fact]
    [Trait("Scenario", "LVE-S39")]
    public async Task Leave_GivenLoggedTime_IsApprovedOnlyOnceItIsDeleted()
    {
        await LoggedDayAsync();
        var request = await PendingAsync(PastMonday, halfDay: false);

        var refused = await Should.ThrowAsync<DomainException>(() => Leave().DecideAsync(_admin, request, new DecisionInput(true, null)));
        await _db.Set<WorkLog>().ExecuteDeleteAsync();
        await Leave().DecideAsync(_admin, request, new DecisionInput(true, null));

        refused.ErrorCode.ShouldBe(ErrorCodes.LeaveConflictsWithWorklogs);
        (await _db.Set<LeaveRequest>().AsNoTracking().SingleAsync()).Status.ShouldBe("APPROVED");
    }

    [Fact]
    [Trait("Scenario", "LVE-S40")]
    public async Task Leave_GivenHalfADayWithLoggedTime_IsApproved()
    {
        await LoggedDayAsync();
        var request = await PendingAsync(PastMonday, halfDay: true);

        await Leave().DecideAsync(_admin, request, new DecisionInput(true, null));

        (await _db.Set<LeaveRequest>().AsNoTracking().SingleAsync()).Status.ShouldBe("APPROVED");
    }

    [Fact]
    public async Task Log_GivenSomeoneElsesTask_IsRefused()
    {
        var task = new WorkTask { Key = "OWN-1", ProjectId = _project, Number = 1, Title = "Theirs", Priority = "MEDIUM", Status = "TODO", AssigneeId = _person };
        _db.Set<WorkTask>().Add(task);
        await _db.SaveChangesAsync();
        var today = DateOnly.FromDateTime(DateTime.Now);

        var refused = await Should.ThrowAsync<DomainException>(
            () => Logs().SaveAsync(_admin, null, new WorkLogInput(_project, task.Id, _activity, today, 30, null, ReasonFor(today))));

        refused.ErrorCode.ShouldBe(ErrorCodes.ValidationFailed);
        await _db.Set<WorkTask>().Where(item => item.Id == task.Id).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Task_GivenAMemberWhoIsNotTheAssignee_CannotBeMovedOrHandedOn()
    {
        await JoinProjectAsync();
        var task = new WorkTask { Key = "SCN-9", ProjectId = _project, Number = 9, Title = "Theirs", Priority = "MEDIUM", Status = "TODO", AssigneeId = _admin };
        _db.Set<WorkTask>().Add(task);
        await _db.SaveChangesAsync();

        var moved = await Should.ThrowAsync<DomainException>(() => Tasks().MoveAsync(_person, task.Id, new TaskStatusInput("IN_PROGRESS", null)));
        var taken = await Should.ThrowAsync<DomainException>(
            () => Tasks().CreateAsync(_person, new TaskInput(_project, "For someone", null, null, null, null, _admin)));
        var seen = await Tasks().GetAsync(_person, task.Id);

        moved.ErrorCode.ShouldBe(ErrorCodes.Forbidden);
        taken.ErrorCode.ShouldBe(ErrorCodes.Forbidden);
        seen.AllowedStatuses.ShouldBeEmpty();
        await _db.Set<WorkTask>().Where(item => item.Id == task.Id).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Log_GivenACompletedProject_IsRefused()
    {
        (await _db.Projects.SingleAsync(project => project.Id == _project)).Status = ProjectStatus.Completed;
        await _db.SaveChangesAsync();

        var refused = await Should.ThrowAsync<DomainException>(() => SaveLogAsync(null, Today(), 30));

        refused.ErrorCode.ShouldBe(ErrorCodes.InvalidState);
    }

    [Fact]
    public async Task Log_WhenDeleted_IsKeptButNoLongerCounted()
    {
        await SaveLogAsync(null, Today(), 30);
        var id = await _db.Set<WorkLog>().Where(log => log.EmployeeId == _admin).Select(log => log.Id).SingleAsync();

        await Logs().DeleteAsync(_admin, id);

        (await LoggedAsync()).ShouldBe(0);
        (await _db.Set<WorkLog>().IgnoreQueryFilters().AnyAsync(log => log.Id == id && log.IsDeleted)).ShouldBeTrue();
    }

    private async Task JoinProjectAsync()
    {
        _db.Set<ProjectMember>().Add(new ProjectMember { ProjectId = _project, EmployeeId = _person, JoinedOn = new DateOnly(2020, 1, 1) });
        await _db.SaveChangesAsync();
    }

    private TaskService Tasks() => new(_db, new ProjectAccess(_db, Permissions(), Access()), new SettingsService(_db, Access()));

    private async Task<Guid> PendingAsync(DateOnly date, bool halfDay)
    {
        var type = await TypeAsync(LeaveBehavior.Standard);
        await Leave().ApplyAsync(_person, new LeaveInput(type, date, date, halfDay, null));
        return await _db.Set<LeaveRequest>().Select(entry => entry.Id).SingleAsync();
    }

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.Now);

    // Never more than six days back, so always inside the editing window.
    private static DateOnly LatestOn(DayOfWeek day) => Today().AddDays(-(((int)Today().DayOfWeek - (int)day + 7) % 7));

    private static DateOnly Monday(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private async Task CleanAsync()
    {
        await _db.Set<TimesheetCorrection>().ExecuteDeleteAsync();
        await _db.Set<Timesheet>().ExecuteDeleteAsync();
        await _db.Set<WorkLog>().ExecuteDeleteAsync();
        await _db.Set<LeaveRequest>().ExecuteDeleteAsync();
        await _db.Set<Notification>().ExecuteDeleteAsync();
        await _db.Set<WorkTask>().IgnoreQueryFilters().Where(task => _db.Projects.Any(project => project.Id == task.ProjectId && project.Code == "SCN")).ExecuteDeleteAsync();
        await _db.Set<ProjectMember>().IgnoreQueryFilters().Where(member => _db.Employees.Any(person => person.Id == member.EmployeeId && person.Email == Email)).ExecuteDeleteAsync();
        await _db.EmployeeManagerAssignments.IgnoreQueryFilters().Where(line => _db.Employees.Any(person => person.Id == line.EmployeeId && person.Email == Email)).ExecuteDeleteAsync();
        await _db.Employees.IgnoreQueryFilters().Where(person => person.Email == Email).ExecuteDeleteAsync();
        await _db.Projects.IgnoreQueryFilters().Where(project => project.Code == "SCN").ExecuteDeleteAsync();
        await _db.ActivityTypes.IgnoreQueryFilters().Where(type => type.Code == "SCNWORK").ExecuteDeleteAsync();
        await _db.LeaveTypes.IgnoreQueryFilters().Where(type => type.Code.StartsWith("SCN")).ExecuteDeleteAsync();
        await _db.Holidays.IgnoreQueryFilters().ExecuteDeleteAsync();
        await _db.Offices.IgnoreQueryFilters().Where(office => office.Code.StartsWith("SCN")).ExecuteDeleteAsync();
    }

    private Task SaveLogAsync(Guid? logId, DateOnly date, int minutes) =>
        Logs().SaveAsync(_admin, logId, new WorkLogInput(_project, null, _activity, date, minutes, null, ReasonFor(date)));

    // These tests run on any day of the week, and a weekend log needs a reason.
    private static string? ReasonFor(DateOnly date) => date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? "Release" : null;

    private Task<int> LoggedAsync() => _db.Set<WorkLog>().SumAsync(log => log.Minutes);

    private async Task LoggedDayAsync()
    {
        _db.Set<WorkLog>().Add(new WorkLog { EmployeeId = _person, WorkDate = PastMonday, ActivityTypeId = _activity, Minutes = 480 });
        await _db.SaveChangesAsync();
    }

    private async Task<Guid> SheetAsync(Guid employeeId, DateOnly weekStart, string status)
    {
        var sheet = new Timesheet { EmployeeId = employeeId, WeekStart = weekStart, Status = status };
        _db.Set<Timesheet>().Add(sheet);
        await _db.SaveChangesAsync();
        return sheet.Id;
    }

    private async Task<Guid> TypeAsync(LeaveBehavior behavior)
    {
        var type = new LeaveType { Code = $"SCN{Guid.NewGuid():N}"[..10], Name = $"Scenario {Guid.NewGuid():N}", Behavior = behavior, RequiresApproval = true, AllowHalfDay = true, DeductsFromBalance = false };
        _db.LeaveTypes.Add(type);
        await _db.SaveChangesAsync();
        return type.Id;
    }

    private async Task LeaveRowAsync(DateOnly from, DateOnly to, string status, LeaveBehavior behavior)
    {
        var type = await TypeAsync(behavior);
        _db.Set<LeaveRequest>().Add(new LeaveRequest { EmployeeId = _person, LeaveTypeId = type, FromDate = from, ToDate = to, Days = 1, Status = status });
        await _db.SaveChangesAsync();
    }

    private async Task OfficeAsync(string code, DateOnly? holiday)
    {
        var office = new Office { Code = code, Name = $"Scenario office {code}", TimeZoneId = "Asia/Kolkata", IsActive = false };
        _db.Offices.Add(office);
        if (holiday is { } date)
        {
            _db.Holidays.Add(new Holiday { OfficeId = office.Id, Date = date, Name = "Scenario holiday", Kind = default });
        }

        await _db.SaveChangesAsync();
        await _db.Employees.Where(person => person.Id == _person).ExecuteUpdateAsync(set => set.SetProperty(person => person.OfficeId, office.Id));
        _db.ChangeTracker.Clear();
    }

    private async Task<int[]> ExpectedAsync(DateOnly from, DateOnly to) =>
        [.. (await Days().ExpectedAsync(_person, from, to, default)).OrderBy(day => day.Key).Select(day => day.Value)];

    private PermissionLookup Permissions() => new(_db, _cache, Options.Create(new AuthOptions()));

    private AccountAccess Access() => new(_db, Permissions(), TimeProvider.System);

    private EmployeeScope Scope() => new(_db, Permissions());

    private WorkingDays Days() => new(_db, new WeekOffService(_db, Access(), TimeProvider.System));

    private WorkLogService Logs() =>
        new(_db, new ProjectAccess(_db, Permissions(), Access()), Days(), new WorkLogRules(_db, new SettingsService(_db, Access()), TimeProvider.System));

    private TimesheetService Timesheets() => new(_db, Scope(), Days(), TimeProvider.System);

    private LeaveService Leave() => new(_db, Scope(), Days(), Access(), TimeProvider.System);
}
