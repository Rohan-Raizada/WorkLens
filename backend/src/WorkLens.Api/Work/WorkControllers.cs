#pragma warning disable MA0048, SA1402 // Thin controllers of the daily-work modules are kept together.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Work;
using WorkLens.Domain.Common;
using WorkLens.Shared;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Api.Work;

public abstract class CallerController(ICurrentUserContext currentUser) : ControllerBase
{
    protected Guid CallerId => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);
}

[ApiController]
[Route("api/v1/tasks")]
public sealed class TasksController(ITaskService tasks, ICurrentUserContext user) : CallerController(user)
{
    [HttpGet, HasPermission(P.TasksView)]
    public async Task<IActionResult> ListAsync([FromQuery] Guid? projectId, [FromQuery] string? status, [FromQuery] bool? mine, [FromQuery] string? q, CancellationToken cancellationToken) =>
        Ok(await tasks.ListAsync(CallerId, new TaskFilter(projectId, status, mine == true, q), cancellationToken));

    [HttpGet("{taskId:guid}"), HasPermission(P.TasksView)]
    public async Task<IActionResult> GetAsync(Guid taskId, CancellationToken cancellationToken) => Ok(await tasks.GetAsync(CallerId, taskId, cancellationToken));

    [HttpPost, HasPermission(P.TasksManage)]
    public async Task<IActionResult> CreateAsync([FromBody] TaskInput input, CancellationToken cancellationToken) => Ok(await tasks.CreateAsync(CallerId, input, cancellationToken));

    [HttpPut("{taskId:guid}"), HasPermission(P.TasksManage)]
    public async Task<IActionResult> UpdateAsync(Guid taskId, [FromBody] TaskInput input, CancellationToken cancellationToken) => Ok(await tasks.UpdateAsync(CallerId, taskId, input, cancellationToken));

    [HttpPost("{taskId:guid}/status"), HasPermission(P.TasksTransition)]
    public async Task<IActionResult> MoveAsync(Guid taskId, [FromBody] TaskStatusInput input, CancellationToken cancellationToken) => Ok(await tasks.MoveAsync(CallerId, taskId, input, cancellationToken));

    [HttpPost("{taskId:guid}/comments"), HasPermission(P.TasksComment)]
    public async Task<IActionResult> CommentAsync(Guid taskId, [FromBody] TextInput input, CancellationToken cancellationToken) => Ok(await tasks.CommentAsync(CallerId, taskId, input, cancellationToken));
}

[ApiController]
[Route("api/v1/lookups")]
[Authorize]
public sealed class LookupsController(ITaskService tasks, ICurrentUserContext user) : CallerController(user)
{
    [HttpGet("{kind}")]
    public async Task<IActionResult> GetAsync(string kind, [FromQuery] Guid? projectId, CancellationToken cancellationToken) => Ok(await tasks.LookupAsync(kind, CallerId, projectId, cancellationToken));
}

[ApiController]
[Route("api/v1/worklogs")]
public sealed class WorkLogsController(IWorkLogService logs, ICurrentUserContext user, TimeProvider clock) : CallerController(user)
{
    [HttpGet, HasPermission(P.WorkLogsView)]
    public async Task<IActionResult> ListAsync([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken)
    {
        var start = from ?? DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        return Ok(await logs.RangeAsync(CallerId, start, to ?? start, cancellationToken));
    }

    [HttpPost, HasPermission(P.WorkLogsCreate)]
    public async Task<IActionResult> CreateAsync([FromBody] WorkLogInput input, CancellationToken cancellationToken)
    {
        await logs.SaveAsync(CallerId, null, input, cancellationToken);
        return NoContent();
    }

    [HttpPut("{logId:guid}"), HasPermission(P.WorkLogsEdit)]
    public async Task<IActionResult> UpdateAsync(Guid logId, [FromBody] WorkLogInput input, CancellationToken cancellationToken)
    {
        await logs.SaveAsync(CallerId, logId, input, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{logId:guid}"), HasPermission(P.WorkLogsEdit)]
    public async Task<IActionResult> DeleteAsync(Guid logId, CancellationToken cancellationToken)
    {
        await logs.DeleteAsync(CallerId, logId, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/blockers")]
public sealed class BlockersController(IBlockerService blockers, ICurrentUserContext user) : CallerController(user)
{
    [HttpGet, HasPermission(P.BlockersView)]
    public async Task<IActionResult> ListAsync([FromQuery] string? status, CancellationToken cancellationToken) => Ok(await blockers.ListAsync(CallerId, status, cancellationToken));

    [HttpPost, HasPermission(P.BlockersRaise)]
    public async Task<IActionResult> RaiseAsync([FromBody] BlockerInput input, CancellationToken cancellationToken)
    {
        await blockers.RaiseAsync(CallerId, input, cancellationToken);
        return NoContent();
    }

    [HttpPost("{blockerId:guid}/resolve"), HasPermission(P.BlockersResolve)]
    public async Task<IActionResult> ResolveAsync(Guid blockerId, [FromBody] TextInput input, CancellationToken cancellationToken)
    {
        await blockers.ResolveAsync(CallerId, blockerId, input, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController(INotificationService notifications, ICurrentUserContext user) : CallerController(user)
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) => Ok(await notifications.ListAsync(CallerId, cancellationToken));

    [HttpPost("read")]
    public async Task<IActionResult> ReadAsync([FromQuery] Guid? id, CancellationToken cancellationToken)
    {
        await notifications.ReadAsync(CallerId, id, cancellationToken);
        return NoContent();
    }
}
