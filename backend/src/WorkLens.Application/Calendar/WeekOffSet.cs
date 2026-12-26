namespace WorkLens.Application.Calendar;

public sealed record WeekOffSet(DateOnly EffectiveFrom, IReadOnlyList<WeekOffRule> Rules);
