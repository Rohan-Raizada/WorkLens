#pragma warning disable MA0048
namespace WorkLens.Application.Work;

public sealed record ReviewSection(string Title, ReportTable Table);

public sealed record ReviewPack(string EmployeeName, DateOnly From, DateOnly To, IReadOnlyList<ReviewSection> Sections);

/// <summary>One person's period summary for a performance review (RPT-05).</summary>
public interface IReviewPackService
{
    Task<ReviewPack> BuildAsync(Guid callerId, Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}
