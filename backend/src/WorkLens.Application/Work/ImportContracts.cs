#pragma warning disable MA0048
namespace WorkLens.Application.Work;

public interface IImportService
{
    Task<IReadOnlyList<ImportResult>> ImportEmployeesAsync(Guid callerId, string csv, CancellationToken cancellationToken = default);
}
