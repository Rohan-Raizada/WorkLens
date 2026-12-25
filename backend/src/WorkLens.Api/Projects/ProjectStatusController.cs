using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Projects;
using WorkLens.Domain.Common;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Projects;

/// <summary>The project lifecycle (PRJ-04).</summary>
[ApiController]
[Route("api/v1/projects/{projectId:guid}")]
public sealed class ProjectStatusController(
    IProjectLifecycleService lifecycle,
    ICurrentUserContext currentUser) : ControllerBase
{
    [HttpPost("status")]
    [HasPermission(PermissionCatalog.ProjectsManage)]
    public async Task<IActionResult> ChangeAsync(
        Guid projectId,
        [FromBody] ProjectStatusChange change,
        CancellationToken cancellationToken)
    {
        await lifecycle.ChangeAsync(CallerId(), projectId, Version(), change, cancellationToken);
        return NoContent();
    }

    [HttpPost("unarchive")]
    [HasPermission(PermissionCatalog.ProjectsManage)]
    public async Task<IActionResult> UnarchiveAsync(Guid projectId, CancellationToken cancellationToken)
    {
        await lifecycle.UnarchiveAsync(CallerId(), projectId, Version(), cancellationToken);
        return NoContent();
    }

    [HttpGet("status-history")]
    [HasPermission(PermissionCatalog.ProjectsView)]
    public async Task<IActionResult> HistoryAsync(Guid projectId, CancellationToken cancellationToken) =>
        Ok(await lifecycle.HistoryAsync(CallerId(), projectId, cancellationToken));

    private string Version()
    {
        var version = Request.Headers.IfMatch.ToString().Trim('"');
        return version.Length == 0 ? throw new DomainException(ErrorCodes.PreconditionRequired) : version;
    }

    private Guid CallerId() => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);
}
