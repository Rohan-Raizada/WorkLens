using Microsoft.EntityFrameworkCore;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Checks and small helpers shared by the daily-work services.</summary>
internal static class WorkRules
{
    public static string Text(string? value, string field, int max, int min = 1)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length >= min && trimmed.Length <= max)
        {
            return trimmed;
        }

        var code = trimmed.Length == 0 ? "REQUIRED" : "LENGTH";
        throw Invalid(field, code);
    }

    /// <summary>Text that may be left out, but not longer than its column.</summary>
    public static string? Optional(string? value, string field, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : Text(value, field, max);

    private static DomainException Invalid(string field, string code) =>
        DomainException.ForField(ErrorCodes.ValidationFailed, field, [code]);

    public static T Required<T>(T? value, string field)
        where T : struct =>
        value ?? throw DomainException.ForField(ErrorCodes.ValidationFailed, field, ["REQUIRED"]);

    public static DomainException NotFound() => new(ErrorCodes.ResourceNotFound);

    public static void Notify(WorkLensDbContext db, Guid? employeeId, Guid callerId, string title, string link)
    {
        if (employeeId is { } to && to != callerId)
        {
            db.Set<Notification>().Add(new Notification { EmployeeId = to, Title = title.Length > 200 ? title[..200] : title, Link = link });
        }
    }

    public static async Task<Dictionary<Guid, string>> NamesAsync(WorkLensDbContext db, CancellationToken cancellationToken) =>
        await db.Employees.AsNoTracking().ToDictionaryAsync(employee => employee.Id, employee => employee.DisplayName, cancellationToken);

    /// <summary>The date in the application's time zone.</summary>
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
