using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Work;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Creates accounts from a CSV of first name, last name, email, joining date and role (EMP-07).</summary>
public sealed class ImportService(WorkLensDbContext db, IEmployeeService employees) : IImportService
{
    private const int MaxRows = 200;
    private const int Columns = 5;

    public async Task<IReadOnlyList<ImportResult>> ImportEmployeesAsync(Guid callerId, string csv, CancellationToken cancellationToken = default)
    {
        var lines = csv.ReplaceLineEndings("\n").Split('\n');
        if (lines.Length > MaxRows + 2)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "file", ["LENGTH"]);
        }

        var roles = await db.Roles.AsNoTracking().ToDictionaryAsync(role => role.Name, role => role.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var results = new List<ImportResult>();
        for (var index = 1; index < lines.Length; index++)
        {
            if (!string.IsNullOrWhiteSpace(lines[index]))
            {
                results.Add(await ImportRowAsync(callerId, index + 1, lines[index], roles, cancellationToken));
            }
        }

        return results;
    }

    private async Task<ImportResult> ImportRowAsync(Guid callerId, int line, string text, Dictionary<string, Guid> roles, CancellationToken cancellationToken)
    {
        var cells = text.Split(',').Select(cell => cell.Trim().Trim('"')).ToArray();
        var email = cells.Length > 2 ? cells[2] : string.Empty;
        if (cells.Length != Columns || !roles.TryGetValue(cells[4], out var roleId)
            || !DateOnly.TryParseExact(cells[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var joining))
        {
            return new ImportResult(line, email, false, null, "Expected: first name, last name, email, joining date (yyyy-MM-dd), role name.");
        }

        try
        {
            var created = await employees.CreateAsync(callerId, new NewEmployeeInput(cells[0], cells[1], email, joining, [roleId]), cancellationToken);
            return new ImportResult(line, created.Email, true, created.TemporaryPassword, null);
        }
        catch (DomainException refused)
        {
            db.ChangeTracker.Clear();
            return new ImportResult(line, email, false, null, refused.ErrorCode);
        }
    }
}
