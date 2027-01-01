using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Projects;
using WorkLens.Domain.Common;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Projects;

/// <summary>Projects (PRJ-01, PRJ-02). The service narrows every call to what the caller may reach.</summary>
[ApiController]
[Route("api/v1/projects")]
public sealed class ProjectsController(IProjectService projects, ICurrentUserContext currentUser) : ControllerBase
{
    [HttpGet]
    [HasPermission(PermissionCatalog.ProjectsView)]
    public async Task<IActionResult> ListAsync(
        [FromQuery] ProjectListQuery query,
        CancellationToken cancellationToken) =>
        Ok(await projects.ListAsync(CallerId(), query, cancellationToken));

    [HttpGet("{projectId:guid}")]
    [HasPermission(PermissionCatalog.ProjectsView)]
    public async Task<IActionResult> GetAsync(Guid projectId, CancellationToken cancellationToken) =>
        Ok(await projects.GetAsync(CallerId(), projectId, cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.ProjectsManage)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] ProjectInput input,
        CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await projects.CreateAsync(CallerId(), input, cancellationToken));

    [HttpPut("{projectId:guid}")]
    [HasPermission(PermissionCatalog.ProjectsManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid projectId,
        [FromBody] ProjectInput input,
        CancellationToken cancellationToken)
    {
        var version = Request.Headers.IfMatch.ToString().Trim('"');
        return version.Length == 0
            ? throw new DomainException(ErrorCodes.PreconditionRequired)
            : Ok(await projects.UpdateAsync(CallerId(), projectId, version, input, cancellationToken));
    }

    private Guid CallerId() => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);
}
