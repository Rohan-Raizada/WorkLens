namespace WorkLens.Application.Settings;

/// <summary>One setting: its default and what it accepts. A null range means a yes/no setting.</summary>
public sealed record SettingDefinition(
    string Key,
    string Default,
    decimal? Min = null,
    decimal? Max = null,
    decimal Step = 1)
{
    public bool IsToggle => Min is null;
}
