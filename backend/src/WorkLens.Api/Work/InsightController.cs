using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Work;
using WorkLens.Domain.Common;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Api.Work;

[ApiController]
[Route("api/v1/insights")]
public sealed class InsightController(IInsightService insights, IReviewPackService reviews, ICurrentUserContext user) : CallerController(user)
{
    [HttpGet("dashboard"), Authorize]
    public async Task<IActionResult> DashboardAsync(CancellationToken cancellationToken) => Ok(await insights.DashboardAsync(CallerId, cancellationToken));

    [HttpGet("review/{employeeId:guid}"), HasPermission(P.ReportsViewTeam)]
    public async Task<IActionResult> ReviewAsync(Guid employeeId, [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken cancellationToken) =>
        Ok(await reviews.BuildAsync(CallerId, employeeId, from, to, cancellationToken));

    [HttpGet("projects/{projectId:guid}"), HasPermission(P.TasksView)]
    public async Task<IActionResult> ProjectAsync(Guid projectId, CancellationToken cancellationToken) => Ok(await insights.ProjectAsync(CallerId, projectId, cancellationToken));
}
