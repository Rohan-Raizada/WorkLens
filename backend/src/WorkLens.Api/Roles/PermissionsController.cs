using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Domain.Constants;

namespace WorkLens.Api.Roles;

/// <summary>The catalog of everything a role can be given, grouped for the editor.</summary>
[ApiController]
[Route("api/v1/permissions")]
public sealed class PermissionsController : ControllerBase
{
    [HttpGet]
    [HasPermission(PermissionCatalog.RolesManage)]
    public IActionResult List() => Ok(PermissionCatalog.All
        .Where(permission => PermissionCatalog.IsChoosable(permission.Code))
        .GroupBy(permission => permission.GroupName, StringComparer.Ordinal)
        .Select(group => new
        {
            Module = group.Key,
            Permissions = group.Select(permission => new
            {
                permission.Code,
                permission.Description,
                Requires = PermissionDependencies.Of(permission.Code),
            }),
        }));
}
