#pragma warning disable MA0048 // The two records behind outgoing mail are kept together.
using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A mail waiting to be sent, or sent (NTF-02).</summary>
public sealed class EmailMessage : EntityBase
{
    public required string ToAddress { get; init; }
    public required string Subject { get; init; }
    public required string Body { get; set; }
    public required DateTime CreatedUtc { get; init; }
    public required DateTime NextAttemptUtc { get; set; }
    public int Attempts { get; set; }
    public DateTime? SentUtc { get; set; }
    public string? LastError { get; set; }
}

/// <summary>Hash of a single-use link that lets a person choose a new password (AUTH-03).</summary>
public sealed class PasswordResetToken : EntityBase
{
    public required Guid EmployeeId { get; init; }
    public required string TokenHash { get; init; }
    public required DateTime CreatedUtc { get; init; }
    public required DateTime ExpiresUtc { get; init; }
    public DateTime? UsedUtc { get; set; }
}

/// <summary>Hash of a password the person used before, so it cannot be chosen again (AUTH-04).</summary>
public sealed class PreviousPassword : EntityBase
{
    public required Guid EmployeeId { get; init; }
    public required string PasswordHash { get; init; }
    public required DateTime CreatedUtc { get; init; }
}
