#pragma warning disable MA0048
namespace WorkLens.Application.Work;

public sealed record ReportTable(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);

public sealed record DashboardCard(string Label, string Value, string Link);

public sealed record AuditRow(Guid Id, DateTime AtUtc, string Actor, string Entity, string EntityId, string Action, string? OldValues, string? NewValues);

public sealed record AuditPage(int TotalCount, IReadOnlyList<AuditRow> Items);

public sealed record SetupStep(string Label, bool Done, string Link);

public sealed record FeatureSwitch(string Key, string Label, bool Enabled);

public sealed record SwitchInput(bool? Enabled);

public sealed record ImportResult(int Line, string Email, bool Created, string? TemporaryPassword, string? Problem);

public interface IReportService
{
    Task<ReportTable> RunAsync(Guid callerId, string kind, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}

/// <summary>Whether the caller logs their own time, and keeps features that are switched off for others.</summary>
public sealed record WorkProfile(bool TracksWork, bool KeepsAllFeatures);

public interface IOverviewService
{
    Task<WorkProfile> WorkProfileAsync(Guid callerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DashboardCard>> DashboardAsync(Guid callerId, CancellationToken cancellationToken = default);
    Task<AuditPage> AuditAsync(int page, string? entity, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SetupStep>> SetupAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FeatureSwitch>> SwitchesAsync(CancellationToken cancellationToken = default);
    Task SetSwitchAsync(string key, bool enabled, CancellationToken cancellationToken = default);
}
