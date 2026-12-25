namespace WorkLens.Application.Settings;

/// <summary>Application settings (CFG-03).</summary>
public interface ISettingsService
{
    /// <summary>The value in force for every setting.</summary>
    Task<IReadOnlyDictionary<string, string>> ValuesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SettingItem>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves every change or none of them.</summary>
    Task<IReadOnlyList<SettingItem>> SaveAsync(
        IReadOnlyList<SettingChange> changes,
        CancellationToken cancellationToken = default);
}
