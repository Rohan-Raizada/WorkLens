namespace WorkLens.Infrastructure.Persistence;

/// <summary>
/// Optional bootstrap administrator settings loaded from user-secrets or environment variables.
/// Passwords must never be committed to source control.
/// </summary>
public sealed class DatabaseSeedOptions
{
    public const string SectionName = "Seed";

    public string? AdminEmail { get; set; }

    public string AdminDisplayName { get; set; } = "System Administrator";

    public string AdminEmployeeCode { get; set; } = "SYS-001";

    public string? AdminPassword { get; set; }

    /// <summary>Adds a made-up organisation for testing. Development only.</summary>
    public bool DemoData { get; set; }

    /// <summary>The password of every demo account.</summary>
    public string? DemoPassword { get; set; }
}
