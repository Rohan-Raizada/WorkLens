using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A setting an administrator has changed (CFG-03). Settings without a row use their default.</summary>
public sealed class SystemSetting : AuditableEntityBase
{
    public required string Key { get; init; }

    public required string Value { get; set; }
}
