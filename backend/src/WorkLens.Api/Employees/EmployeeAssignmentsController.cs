using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Domain.Common;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Employees;

/// <summary>Roles and reporting line (EMP-04). A change needs the version in If-Match.</summary>
[ApiController]
[Route("api/v1/employees/{employeeId:guid}")]
[HasPermission(PermissionCatalog.EmployeesManage)]
public sealed class EmployeeAssignmentsController(
    IEmployeeAssignmentService assignments,
    ICurrentUserContext currentUser) : ControllerBase
{
    [HttpGet("manager-options")]
    public async Task<IActionResult> ManagerOptionsAsync(Guid employeeId, CancellationToken cancellationToken) =>
        Ok(await assignments.ListManagerOptionsAsync(employeeId, cancellationToken));

    [HttpPut("roles")]
    public async Task<IActionResult> SetRolesAsync(
        Guid employeeId,
        [FromBody] RolesRequest request,
        CancellationToken cancellationToken) =>
        Ok(await assignments.SetRolesAsync(
            CallerId(), employeeId, RequiredVersion(), request.RoleIds, cancellationToken));

    [HttpPut("manager")]
    public async Task<IActionResult> SetManagerAsync(
        Guid employeeId,
        [FromBody] ManagerRequest request,
        CancellationToken cancellationToken) =>
        Ok(await assignments.SetManagerAsync(
            CallerId(), employeeId, RequiredVersion(), request.ManagerId, cancellationToken));

    private Guid CallerId() => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
