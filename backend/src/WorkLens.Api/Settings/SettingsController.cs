using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Settings;
using WorkLens.Domain.Constants;

namespace WorkLens.Api.Settings;

/// <summary>
/// Application settings (CFG-03). Anyone signed in may read the values in force;
/// the full list and changes need settings.manage.
/// </summary>
[ApiController]
[Route("api/v1/settings")]
[Authorize]
public sealed class SettingsController(ISettingsService settings) : ControllerBase
{
    [HttpGet("effective")]
    public async Task<IActionResult> EffectiveAsync(CancellationToken cancellationToken) =>
        Ok(await settings.ValuesAsync(cancellationToken));

    [HttpGet]
    [HasPermission(PermissionCatalog.SettingsManage)]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) =>
        Ok(await settings.ListAsync(cancellationToken));

    [HttpPut]
    [HasPermission(PermissionCatalog.SettingsManage)]
    public async Task<IActionResult> SaveAsync(
        [FromBody] IReadOnlyList<SettingChange> changes,
        CancellationToken cancellationToken) =>
        Ok(await settings.SaveAsync(changes, cancellationToken));
}
