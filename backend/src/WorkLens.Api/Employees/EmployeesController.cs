using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Domain.Common;
using WorkLens.Domain.Constants;
using WorkLens.Shared;
using WorkLens.Shared.Paging;

namespace WorkLens.Api.Employees;

/// <summary>
/// Employee accounts (EMP-02). Listing also needs employees.manage until teams exist to narrow what a
/// view-only holder may see.
/// </summary>
[ApiController]
[Route("api/v1/employees")]
[HasPermission(PermissionCatalog.EmployeesManage)]
public sealed class EmployeesController(IEmployeeService employees, ICurrentUserContext currentUser) : ControllerBase
{
    private const string NoStore = "no-store";

    [HttpGet]
    public async Task<IActionResult> ListAsync(
        [FromQuery] int page = PagingLimits.DefaultPageNumber,
        [FromQuery] int pageSize = PagingLimits.DefaultPageSize,
        [FromQuery] string? q = null,
        [FromQuery] Guid? teamId = null,
        [FromQuery] Guid? roleId = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default) =>
        Ok(await employees.ListAsync(
            new PageRequest { Page = page, PageSize = pageSize },
            new EmployeeQuery(q, teamId, roleId, status),
            cancellationToken));

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] NewEmployeeInput input,
        CancellationToken cancellationToken)
    {
        var created = await employees.CreateAsync(CallerId(), input, cancellationToken);
        Response.Headers.CacheControl = NoStore;
        return Created($"/api/v1/employees/{created.Id}", created);
    }

    [HttpPost("{employeeId:guid}/reset-password")]
    public async Task<IActionResult> ResetPasswordAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var reset = await employees.ResetPasswordAsync(CallerId(), employeeId, cancellationToken);
        Response.Headers.CacheControl = NoStore;
        return Ok(reset);
    }

    private Guid CallerId() => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);
}
