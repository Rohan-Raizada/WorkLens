using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Offices;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Offices;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class OfficeServiceTests(TestDatabase database) : IAsyncLifetime
{
    private const string Zone = "Asia/Kolkata";

    public Task InitializeAsync() => Task.CompletedTask;

    // Other tests create people without an office, which is only allowed while no office is active.
    public async Task DisposeAsync()
    {
        await RunAsync((_, context) =>
            context.Offices.ExecuteUpdateAsync(update => update.SetProperty(office => office.IsActive, false)));
    }

    /// <summary>CFG-S50: a time zone that does not exist is refused.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S50")]
    public async Task Create_GivenUnknownTimeZone_IsRefused()
    {
        var failure = await Should.ThrowAsync<DomainException>(
            () => CreateAsync("MARS", "Mars base", "Mars/Olympus"));

        failure.ErrorCode.ShouldBe(ErrorCodes.TimezoneInvalid);
    }

    /// <summary>CFG-S51: the time zone is fixed once somebody belongs to the office.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S51")]
    public async Task Update_OfTheTimeZoneWithStaff_IsRefused()
    {
        var office = await CreateAsync("ZONE", "Zone office", Zone);
        await AddStaffAsync(office.Id, "zone.staff@worklens.test");

        var failure = await Should.ThrowAsync<DomainException>(() => RunAsync((service, _) =>
            service.UpdateAsync(office.Id, office.Version, new("ZONE", "Zone office", "Europe/London"))));

        failure.ErrorCode.ShouldBe(ErrorCodes.OfficeTimezoneLocked);
    }

    /// <summary>CFG-S56: an office with active employees stays open.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S56")]
    public async Task Deactivate_WithStaff_IsRefused()
    {
        var office = await CreateAsync("BUSY", "Busy office", Zone);
        await CreateAsync("SPARE", "Spare office", Zone);
        await AddStaffAsync(office.Id, "busy.staff@worklens.test");

        var failure = await Should.ThrowAsync<DomainException>(() => DeactivateAsync(office));

        failure.ErrorCode.ShouldBe(ErrorCodes.OfficeInUse);
    }

    /// <summary>CFG-S57: the last active office cannot be closed.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S57")]
    public async Task Deactivate_TheOnlyOffice_IsRefused()
    {
        var office = await CreateAsync("ONLY", "Only office", Zone);

        var failure = await Should.ThrowAsync<DomainException>(() => DeactivateAsync(office));

        failure.ErrorCode.ShouldBe(ErrorCodes.LastActiveOffice);
    }

    /// <summary>CFG-S170: the first office takes in everyone who has none, and codes stay unique.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S170")]
    public async Task Create_TheFirstOffice_AssignsPeopleWithoutOne()
    {
        var id = await AddStaffAsync(officeId: null, "homeless@worklens.test");

        var office = await CreateAsync("FIRST", "First office", Zone);
        var duplicate = await Should.ThrowAsync<DomainException>(() => CreateAsync("first", "Another", Zone));

        var assigned = await RunAsync((_, context) =>
            context.Employees.Where(entry => entry.Id == id).Select(entry => entry.OfficeId).SingleAsync());
        assigned.ShouldBe(office.Id);
        duplicate.ErrorCode.ShouldBe(ErrorCodes.OfficeCodeExists);
    }

    private async Task<T> RunAsync<T>(Func<OfficeService, WorkLensDbContext, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        var access = new AccountAccess(context, lookup, TimeProvider.System);
        return await action(new OfficeService(context, access), context);
    }

    private Task<OfficeSummary> CreateAsync(string code, string name, string zone) =>
        RunAsync((service, _) => service.CreateAsync(new(code, name, zone)));

    private Task<bool> DeactivateAsync(OfficeSummary office) => RunAsync(async (service, _) =>
    {
        await service.DeactivateAsync(office.Id, office.Version);
        return true;
    });

    private Task<Guid> AddStaffAsync(Guid? officeId, string email) => RunAsync(async (_, context) =>
    {
        var employee = new Employee
        {
            EmployeeCode = $"O-{email[..email.IndexOf('@', StringComparison.Ordinal)]}",
            Email = email,
            DisplayName = "Test Person",
            PasswordHash = "not-used",
            JoinDate = new DateOnly(2026, 1, 1),
            OfficeId = officeId,
        };
        context.Employees.Add(employee);
        await context.SaveChangesAsync();
        return employee.Id;
    });
}
