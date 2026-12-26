namespace WorkLens.Application.Calendar;

public sealed record HolidaySummary(Guid Id, Guid OfficeId, DateOnly Date, string Name, string Kind, string Version);
