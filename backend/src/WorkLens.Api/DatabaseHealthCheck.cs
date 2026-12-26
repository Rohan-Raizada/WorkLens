using Microsoft.Extensions.Diagnostics.HealthChecks;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Api;

/// <summary>Ready only when the database answers (PLT-11).</summary>
internal sealed class DatabaseHealthCheck(WorkLensDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
}
