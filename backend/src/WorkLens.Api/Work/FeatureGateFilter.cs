using Microsoft.AspNetCore.Mvc.Filters;
using WorkLens.Application.Work;
using WorkLens.Shared;

namespace WorkLens.Api.Work;

/// <summary>A switched-off feature answers as if it did not exist (CFG-08).</summary>
public sealed class FeatureGateFilter(IOverviewService overview) : IAsyncActionFilter
{
    private static readonly HashSet<string> Switchable = new(StringComparer.OrdinalIgnoreCase)
    {
        "tasks", "blockers", "leave", "timesheets", "events", "reports",
    };

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var parts = context.HttpContext.Request.Path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];
        // Only a switchable feature needs the lookup.
        if (parts.Length > 2 && Switchable.Contains(parts[2]))
        {
            var switches = await overview.SwitchesAsync(context.HttpContext.RequestAborted);
            if (switches.Any(entry => !entry.Enabled && string.Equals(entry.Key, parts[2], StringComparison.OrdinalIgnoreCase)))
            {
                throw new DomainException(ErrorCodes.ResourceNotFound);
            }
        }

        await next();
    }
}
