using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Infrastructure.Projects;

/// <summary>
/// What the caller's permissions let them reach. Organisation-wide reach follows reports.view.all,
/// so no rule names a role.
/// </summary>
public sealed record ProjectCaller(Guid Id, IReadOnlySet<string> Permissions)
{
    public bool SeesAll => Permissions.Contains(P.ReportsViewAll);

    public bool CanManage(Guid ownerId) => Holds(P.ProjectsManage, ownerId);

    public bool CanManageMembers(Guid ownerId) => Holds(P.ProjectsMembersManage, ownerId);

    private bool Holds(string permission, Guid ownerId) =>
        Permissions.Contains(permission) && (SeesAll || ownerId == Id);
}
