namespace WorkLens.Application.Calendar;

public sealed record HolidayInput(Guid? OfficeId, int Year, DateOnly? Date, string? Name, string? Kind);
