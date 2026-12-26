namespace WorkLens.Application.Calendar;

/// <summary>Weekly off days of an office (CFG-04).</summary>
public interface IWeekOffService
{
    Task<WeekOffSchedule> GetAsync(Guid officeId, CancellationToken cancellationToken = default);

    Task<WeekOffSchedule> ChangeAsync(
        Guid officeId,
        string version,
        WeekOffChange change,
        CancellationToken cancellationToken = default);
}
