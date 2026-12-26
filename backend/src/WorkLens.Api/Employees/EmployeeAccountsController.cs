using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Domain.Common;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Employees;

/// <summary>One account (EMP-03). A change needs the version from the ETag in If-Match.</summary>
[ApiController]
[Route("api/v1/employees/{employeeId:guid}")]
public sealed class EmployeeAccountsController(
    IEmployeeLifecycleService employees,
    IEmployeeScope scope,
    ICurrentUserContext currentUser) : ControllerBase
{
    [HttpGet]
    [HasPermission(PermissionCatalog.EmployeesView)]
    public async Task<IActionResult> GetAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var visible = await scope.VisibleIdsAsync(CallerId(), cancellationToken);
        if (visible is not null && !visible.Contains(employeeId))
        {
            throw new DomainException(ErrorCodes.ResourceNotFound);
        }

        return WithVersion(await employees.GetAsync(employeeId, cancellationToken));
    }

    [HttpPut]
    [HasPermission(PermissionCatalog.EmployeesManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid employeeId,
        [FromBody] EmployeeChanges changes,
        CancellationToken cancellationToken) =>
        WithVersion(await employees.UpdateAsync(
            CallerId(), employeeId, RequiredVersion(), changes, cancellationToken));

    [HttpPost("deactivate")]
    [HasPermission(PermissionCatalog.EmployeesManage)]
    public async Task<IActionResult> DeactivateAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        await employees.DeactivateAsync(CallerId(), employeeId, RequiredVersion(), cancellationToken);
        return NoContent();
    }

    [HttpPost("reactivate")]
    [HasPermission(PermissionCatalog.EmployeesManage)]
    public async Task<IActionResult> ReactivateAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var credential = await employees.ReactivateAsync(CallerId(), employeeId, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(credential);
    }

    private OkObjectResult WithVersion(EmployeeDetail employee)
    {
        Response.Headers.ETag = $"\"{employee.Version}\"";
        return Ok(employee);
    }

    private Guid CallerId() => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
