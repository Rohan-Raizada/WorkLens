namespace WorkLens.Application.Offices;

/// <summary>Offices and their time zones (CFG-04).</summary>
public interface IOfficeService
{
    Task<IReadOnlyList<OfficeSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<OfficeSummary> CreateAsync(OfficeInput input, CancellationToken cancellationToken = default);

    Task<OfficeSummary> UpdateAsync(
        Guid officeId,
        string version,
        OfficeInput input,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(Guid officeId, string version, CancellationToken cancellationToken = default);
}
