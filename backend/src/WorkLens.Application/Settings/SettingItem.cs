namespace WorkLens.Application.Settings;

/// <summary>A setting as shown to an administrator. The version is empty while it is still the default.</summary>
public sealed record SettingItem(string Key, string Value, string Version);
