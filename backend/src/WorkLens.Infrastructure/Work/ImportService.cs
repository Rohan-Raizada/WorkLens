using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Creates accounts from a CSV of first name, last name, email, joining date, role and,
/// optionally, an office code or name (EMP-07).</summary>
public sealed class ImportService(WorkLensDbContext db, IEmployeeService employees) : IImportService
{
    private const int MaxRows = 200;
    private const int Columns = 5;
    private const int ColumnsWithOffice = 6;
    private const string Expected = "Expected: first name, last name, email, joining date (yyyy-MM-dd), role name and, optionally, office.";
    private const string UnknownOffice = "There is no active office with that code or name.";

    public async Task<IReadOnlyList<ImportResult>> ImportEmployeesAsync(Guid callerId, string csv, CancellationToken cancellationToken = default)
    {
        var lines = csv.ReplaceLineEndings("\n").Split('\n');
        if (lines.Length > MaxRows + 2)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "file", ["LENGTH"]);
        }

        var roles = await db.Roles.AsNoTracking().ToDictionaryAsync(role => role.Name, role => role.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var offices = await db.Offices.AsNoTracking().Where(office => office.IsActive).ToListAsync(cancellationToken);
        var results = new List<ImportResult>();
        for (var index = 1; index < lines.Length; index++)
        {
            if (!string.IsNullOrWhiteSpace(lines[index]))
            {
                results.Add(await ImportRowAsync(callerId, index + 1, lines[index], roles, offices, cancellationToken));
            }
        }

        return results;
    }

    private async Task<ImportResult> ImportRowAsync(Guid callerId, int line, string text, Dictionary<string, Guid> roles, List<Office> offices, CancellationToken cancellationToken)
    {
        var cells = text.Split(',').Select(cell => cell.Trim().Trim('"')).ToArray();
        var email = cells.Length > 2 ? cells[2] : string.Empty;
        if (cells.Length is not (Columns or ColumnsWithOffice) || !roles.TryGetValue(cells[4], out var roleId)
            || !DateOnly.TryParseExact(cells[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var joining))
        {
            return new ImportResult(line, email, false, null, Expected);
        }

        var named = cells.Length == ColumnsWithOffice ? cells[5] : string.Empty;
        var office = OfficeFor(named, offices);
        if (office is null && named.Length > 0)
        {
            return new ImportResult(line, email, false, null, UnknownOffice);
        }

        try
        {
            var created = await employees.CreateAsync(callerId, new NewEmployeeInput(cells[0], cells[1], email, joining, [roleId], OfficeId: office?.Id), cancellationToken);
            return new ImportResult(line, created.Email, true, created.TemporaryPassword, null);
        }
        catch (DomainException refused)
        {
            db.ChangeTracker.Clear();
            return new ImportResult(line, email, false, null, refused.ErrorCode);
        }
    }

    /// <summary>The named office, or the only one when the row names none.</summary>
    private static Office? OfficeFor(string named, List<Office> offices)
    {
        if (named.Length == 0)
        {
            return offices.Count == 1 ? offices[0] : null;
        }

        return offices.Find(office => string.Equals(office.Code, named, StringComparison.OrdinalIgnoreCase) || string.Equals(office.Name, named, StringComparison.OrdinalIgnoreCase));
    }
}
