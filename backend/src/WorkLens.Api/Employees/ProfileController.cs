using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Domain.Common;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Employees;

/// <summary>The signed-in person's own record (EMP-06).</summary>
[ApiController]
[Route("api/v1/employees/me")]
[Authorize]
public sealed class ProfileController(IProfileService profiles, ICurrentUserContext currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAsync(CancellationToken cancellationToken) =>
        Ok(await profiles.GetAsync(CallerId(), cancellationToken));

    [HttpPut]
    [HasPermission(PermissionCatalog.ProfileEdit)]
    public async Task<IActionResult> UpdateAsync(
        [FromBody] ProfileChanges changes,
        CancellationToken cancellationToken)
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        var version = header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
        return Ok(await profiles.UpdateAsync(CallerId(), version, changes, cancellationToken));
    }

    private Guid CallerId() => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);
}
