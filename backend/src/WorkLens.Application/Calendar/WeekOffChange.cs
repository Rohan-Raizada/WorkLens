namespace WorkLens.Application.Calendar;

public sealed record WeekOffChange(DateOnly? EffectiveFrom, IReadOnlyList<WeekOffRule>? Rules);
