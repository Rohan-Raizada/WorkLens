namespace WorkLens.Application.Settings;

/// <summary>A new value, with the version it was read at.</summary>
public sealed record SettingChange(string Key, string Value, string Version);
