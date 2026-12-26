namespace WorkLens.Application.Calendar;

/// <summary>A day of the week and the occurrences in a month that are off; none listed means all.</summary>
public sealed record WeekOffRule(string? Day, IReadOnlyList<int>? Occurrences);
