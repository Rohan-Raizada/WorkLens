using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Application.Security;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Settings;
using WorkLens.Infrastructure.Work;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

/// <summary>Faults found by trying the screens: CSV import and attendance of cancelled events.</summary>
[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class ScreenFindingTests(TestDatabase database) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        await context.Employees.Where(person => person.Email.StartsWith("import.")).ExecuteUpdateAsync(set => set.SetProperty(person => person.OfficeId, (Guid?)null));
        await context.Offices.Where(office => office.Code.StartsWith("IMP")).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Import_GivenOneOffice_CreatesTheAccountInIt()
    {
        var office = await OfficeAsync("IMP1");

        var result = await ImportAsync("import.one@worklens.test,2026-01-01,Developer");

        result.Created.ShouldBeTrue(result.Problem);
        (await OfficeOfAsync("import.one@worklens.test")).ShouldBe(office);
    }

    [Fact]
    public async Task Import_GivenSeveralOffices_UsesTheNamedOne()
    {
        await OfficeAsync("IMP1");
        var second = await OfficeAsync("IMP2");

        var named = await ImportAsync("import.named@worklens.test,2026-01-01,Developer,imp2");
        var unknown = await ImportAsync("import.unknown@worklens.test,2026-01-01,Developer,nowhere");
        var unnamed = await ImportAsync("import.unnamed@worklens.test,2026-01-01,Developer");

        named.Created.ShouldBeTrue(named.Problem);
        (await OfficeOfAsync("import.named@worklens.test")).ShouldBe(second);
        unknown.Created.ShouldBeFalse();
        unnamed.Problem.ShouldBe(ErrorCodes.EmpOfficeInvalid);
    }

    [Fact]
    public async Task Attendance_GivenACancelledEvent_IsRefused()
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var cancelled = new CompanyEvent { Title = "Off", StartsAt = DateTime.UtcNow, EndsAt = DateTime.UtcNow.AddHours(1), Status = "CANCELLED" };
        context.Set<CompanyEvent>().Add(cancelled);
        await context.SaveChangesAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var events = new EventService(context, Access(context, cache), new WorkLogRules(context, new SettingsService(context, Access(context, cache)), TimeProvider.System), new PermissionLookup(context, cache, Options.Create(new AuthOptions())), TimeProvider.System);

        var refused = await Should.ThrowAsync<DomainException>(() => events.MarkAttendanceAsync(Guid.Empty, cancelled.Id, Guid.Empty, true));

        refused.ErrorCode.ShouldBe(ErrorCodes.InvalidState);
    }

    private static AccountAccess Access(WorkLensDbContext context, MemoryCache cache) =>
        new(context, new PermissionLookup(context, cache, Options.Create(new AuthOptions())), TimeProvider.System);

    private async Task<WorkLens.Application.Work.ImportResult> ImportAsync(string row)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var admin = await context.Employees.Where(person => person.Email == TestDatabase.AdminEmail).Select(person => person.Id).SingleAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var employees = new EmployeeService(context, Access(context, cache), scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), TimeProvider.System);
        var import = new ImportService(context, employees);
        return (await import.ImportEmployeesAsync(admin, $"header\nIra,Test,{row}")).ShouldHaveSingleItem();
    }

    private async Task<Guid> OfficeAsync(string code)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var office = new Office { Code = code, Name = $"Office {code}", TimeZoneId = "Asia/Kolkata" };
        context.Offices.Add(office);
        await context.SaveChangesAsync();
        return office.Id;
    }

    private async Task<Guid?> OfficeOfAsync(string email)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        return await context.Employees.Where(person => person.Email == email).Select(person => person.OfficeId).SingleAsync();
    }
}
