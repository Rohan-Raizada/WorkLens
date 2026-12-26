namespace WorkLens.Application.Calendar;

/// <summary>Holiday calendars by office and year (LVE-01).</summary>
public interface IHolidayService
{
    Task<IReadOnlyList<HolidaySummary>> ListAsync(
        Guid officeId,
        int year,
        CancellationToken cancellationToken = default);

    Task<HolidaySummary> CreateAsync(HolidayInput input, CancellationToken cancellationToken = default);

    Task<HolidaySummary> UpdateAsync(
        Guid holidayId,
        string version,
        HolidayInput input,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid holidayId, string version, CancellationToken cancellationToken = default);

    Task<HolidayCopyResult> CopyAsync(HolidayCopy copy, CancellationToken cancellationToken = default);
}
