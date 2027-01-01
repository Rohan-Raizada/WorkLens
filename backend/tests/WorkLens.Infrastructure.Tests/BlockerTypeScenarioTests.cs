using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.BlockerTypes;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.BlockerTypes;
using WorkLens.Infrastructure.Calendar;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Projects;
using WorkLens.Infrastructure.Settings;
using WorkLens.Infrastructure.Work;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

/// <summary>What blocker types mean for the blockers raised with them.</summary>
[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public sealed class BlockerTypeScenarioTests(TestDatabase database) : IAsyncLifetime, IDisposable
{
    private const string ProjectCode = "BTS";

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private AsyncServiceScope _scope;
    private WorkLensDbContext _db = null!;
    private Guid _admin;
    private Guid _task;

    public async Task InitializeAsync()
    {
        _scope = database.CreateScope();
        _db = _scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        await CleanAsync();
        _admin = await _db.Employees.Where(person => person.Email == TestDatabase.AdminEmail).Select(person => person.Id).SingleAsync();
        await TimeTrackingAdmin.StartAsync(_db, _admin);
        var project = new Project { Code = ProjectCode, Name = "Blocker types", Type = default, OwnerId = _admin, StartDate = new DateOnly(2020, 1, 1) };
        var task = new WorkTask { Key = "BTS-1", ProjectId = project.Id, Number = 1, Title = "Held", Priority = "MEDIUM", Status = "BLOCKED", AssigneeId = _admin };
        _db.Projects.Add(project);
        _db.Set<WorkTask>().Add(task);
        await _db.SaveChangesAsync();
        _task = task.Id;
    }

    public async Task DisposeAsync()
    {
        await TimeTrackingAdmin.StopAsync(_db, _admin);
        await CleanAsync();
        await _scope.DisposeAsync();
    }

    public void Dispose() => _cache.Dispose();

    [Fact]
    [Trait("Scenario", "CFG-S79")]
    public async Task Create_GivenValidInput_IsAuditedAndCodeAndNameStayUnique()
    {
        var type = await Types().CreateAsync(new BlockerTypeInput("ACCESS", "Access"));

        var sameCode = await Should.ThrowAsync<DomainException>(() => Types().CreateAsync(new BlockerTypeInput("ACCESS", "Other")));
        var sameName = await Should.ThrowAsync<DomainException>(() => Types().CreateAsync(new BlockerTypeInput("OTHER", "Access")));

        sameCode.ErrorCode.ShouldBe(ErrorCodes.BlockerTypeCodeExists);
        sameName.ErrorCode.ShouldBe(ErrorCodes.BlockerTypeCodeExists);
        var id = type.Id.ToString();
        (await _db.AuditLogEntries.AnyAsync(entry => entry.EntityId.Contains(id))).ShouldBeTrue();
    }

    [Fact]
    [Trait("Scenario", "CFG-S82")]
    public async Task Deactivate_HidesTheTypeFromNewBlockersButOldOnesKeepItsName()
    {
        var type = await Types().CreateAsync(new BlockerTypeInput("ACCESS", "Access"));
        await BlockerAsync(type.Id);

        await Types().SetActiveAsync(type.Id, type.Version, isActive: false);

        (await Tasks().LookupAsync("blockerTypes", _admin, null)).ShouldBeEmpty();
        var blockers = new BlockerService(_db, Tasks(), new EmployeeScope(_db, Permissions()), TimeProvider.System);
        (await blockers.ListAsync(_admin, "OPEN")).Single(blocker => blocker.TaskId == _task).TypeName.ShouldBe("Access");
    }

    [Fact]
    [Trait("Scenario", "CFG-S84")]
    public async Task Escalate_GivenTwoTypesOfTheSameAge_TreatsThemAlike()
    {
        var first = await Types().CreateAsync(new BlockerTypeInput("ACCESS", "Access"));
        var second = await Types().CreateAsync(new BlockerTypeInput("ENV", "Environment"));
        await BlockerAsync(first.Id);
        await BlockerAsync(second.Id);
        var longAgo = DateTime.UtcNow.AddDays(-21);
        await _db.Set<Blocker>().Where(blocker => blocker.TaskId == _task).ExecuteUpdateAsync(set => set.SetProperty(blocker => blocker.CreatedUtc, longAgo));
        _db.ChangeTracker.Clear();
        var days = new WorkingDays(_db, new WeekOffService(_db, Access(), TimeProvider.System));

        await new ReminderService(_db, days, Settings(), TimeProvider.System).EscalateBlockersAsync();

        var escalated = await _db.Set<Blocker>().AsNoTracking().Where(blocker => blocker.TaskId == _task).Select(blocker => blocker.EscalatedUtc).ToListAsync();
        escalated.Count.ShouldBe(2);
        escalated.ShouldAllBe(at => at != null);
    }

    private async Task BlockerAsync(Guid typeId)
    {
        _db.Set<Blocker>().Add(new Blocker { TaskId = _task, BlockerTypeId = typeId, Description = "Waiting", RaisedById = _admin, Status = "OPEN" });
        await _db.SaveChangesAsync();
    }

    private async Task CleanAsync()
    {
        var tasks = _db.Set<WorkTask>().IgnoreQueryFilters().Where(task => _db.Projects.Any(project => project.Id == task.ProjectId && project.Code == ProjectCode));
        await _db.Set<Blocker>().IgnoreQueryFilters().Where(blocker => tasks.Any(task => task.Id == blocker.TaskId)).ExecuteDeleteAsync();
        await tasks.ExecuteDeleteAsync();
        await _db.Projects.IgnoreQueryFilters().Where(project => project.Code == ProjectCode).ExecuteDeleteAsync();
        await _db.BlockerTypes.IgnoreQueryFilters().ExecuteDeleteAsync();
        await _db.Set<Notification>().ExecuteDeleteAsync();
    }

    private PermissionLookup Permissions() => new(_db, _cache, Options.Create(new AuthOptions()));

    private AccountAccess Access() => new(_db, Permissions(), TimeProvider.System);

    private SettingsService Settings() => new(_db, Access());

    private BlockerTypeService Types() => new(_db, Access());

    private TaskService Tasks() => new(_db, new ProjectAccess(_db, Permissions(), Access()), Settings());
}
