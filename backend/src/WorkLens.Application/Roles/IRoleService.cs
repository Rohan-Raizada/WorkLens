namespace WorkLens.Application.Roles;

/// <summary>The role editor (EMP-08). Rule violations are raised as <c>DomainException</c>.</summary>
public interface IRoleService
{
    Task<IReadOnlyList<RoleSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<RoleDetail> GetAsync(Guid roleId, CancellationToken cancellationToken = default);

    Task<RoleDetail> CreateAsync(Guid callerId, RoleInput input, CancellationToken cancellationToken = default);

    Task<RoleDetail> UpdateAsync(
        Guid callerId,
        Guid roleId,
        string version,
        RoleInput input,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid roleId, string version, CancellationToken cancellationToken = default);
}
