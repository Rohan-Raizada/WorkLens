namespace WorkLens.Application.Calendar;

/// <summary>The week-off sets of an office, oldest first, with the version needed to add one.</summary>
public sealed record WeekOffSchedule(IReadOnlyList<WeekOffSet> Sets, string Version);
