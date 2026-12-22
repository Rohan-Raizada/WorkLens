namespace WorkLens.Shared;

/// <summary>A stable, machine-readable failure: a code the client can switch on and a message key for display.</summary>
public sealed record Error(string Code, string MessageKey)
{
    public static readonly Error None = new(string.Empty, string.Empty);
}
