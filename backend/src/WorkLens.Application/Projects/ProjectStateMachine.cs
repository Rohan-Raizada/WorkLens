using WorkLens.Domain.Entities;
using WorkLens.Shared;

namespace WorkLens.Application.Projects;

/// <summary>The project lifecycle (PRJ-04). Unarchiving is separate: it restores the earlier status.</summary>
public static class ProjectStateMachine
{
    private const int MaxReason = 500;

    public static IReadOnlyList<ProjectStatus> TargetsFrom(ProjectStatus from) => from switch
    {
        ProjectStatus.Planned => [ProjectStatus.Active, ProjectStatus.Archived],
        ProjectStatus.Active => [ProjectStatus.OnHold, ProjectStatus.Completed],
        ProjectStatus.OnHold => [ProjectStatus.Active, ProjectStatus.Completed, ProjectStatus.Archived],
        ProjectStatus.Completed => [ProjectStatus.Active, ProjectStatus.Archived],
        _ => [],
    };

    /// <summary>Returns the reason to record, or throws when the move is not allowed.</summary>
    public static string? Ensure(ProjectStatus from, ProjectStatus to, string? reason)
    {
        if (!TargetsFrom(from).Contains(to))
        {
            throw new DomainException(ErrorCodes.PrjInvalidTransition);
        }

        var text = reason?.Trim();
        var isReopening = from == ProjectStatus.Completed && to == ProjectStatus.Active;
        if (string.IsNullOrEmpty(text))
        {
            return isReopening ? throw new DomainException(ErrorCodes.PrjReasonRequired) : null;
        }

        return text.Length <= MaxReason
            ? text
            : throw DomainException.ForField(ErrorCodes.ValidationFailed, "reason", [ProjectRules.FormatCode]);
    }
}
