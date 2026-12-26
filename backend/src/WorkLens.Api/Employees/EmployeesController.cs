using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Domain.Common;
using WorkLens.Domain.Constants;
using WorkLens.Shared;
using WorkLens.Shared.Paging;

namespace WorkLens.Api.Employees;

/// <summary>Employee accounts (EMP-01, EMP-02). Viewers see only their own part of the organisation.</summary>
[ApiController]
[Route("api/v1/employees")]
public sealed class EmployeesController(
    IEmployeeService employees,
    IEmployeeScope scope,
    ICurrentUserContext currentUser) : ControllerBase
{
    private const string NoStore = "no-store";

    [HttpGet]
    [HasPermission(PermissionCatalog.EmployeesView)]
    public async Task<IActionResult> ListAsync(
        [FromQuery] int page = PagingLimits.DefaultPageNumber,
        [FromQuery] int pageSize = PagingLimits.DefaultPageSize,
        [FromQuery] string? q = null,
        [FromQuery] Guid? teamId = null,
        [FromQuery] Guid? roleId = null,
        [FromQuery] string? status = null,
        [FromQuery] Guid? managerId = null,
        [FromQuery] string? sort = null,
        CancellationToken cancellationToken = default) =>
        Ok(await employees.ListAsync(
            new PageRequest { Page = page, PageSize = pageSize },
            new EmployeeQuery(q, teamId, roleId, status)
            {
                ManagerId = managerId,
                Sort = sort,
                VisibleIds = await scope.VisibleIdsAsync(CallerId(), cancellationToken),
            },
            cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.EmployeesManage)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] NewEmployeeInput input,
        CancellationToken cancellationToken)
    {
        var created = await employees.CreateAsync(CallerId(), input, cancellationToken);
        Response.Headers.CacheControl = NoStore;
        return Created($"/api/v1/employees/{created.Id}", created);
    }

    [HttpPost("{employeeId:guid}/reset-password")]
    [HasPermission(PermissionCatalog.EmployeesManage)]
    public async Task<IActionResult> ResetPasswordAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var reset = await employees.ResetPasswordAsync(CallerId(), employeeId, cancellationToken);
        Response.Headers.CacheControl = NoStore;
        return Ok(reset);
    }

    private Guid CallerId() => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);
}
