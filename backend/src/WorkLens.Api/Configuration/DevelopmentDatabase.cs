using Microsoft.EntityFrameworkCore;
using WorkLens.Infrastructure;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Api.Configuration;

/// <summary>
/// On a developer machine, brings the database up to date and seeds it at startup.
/// Does nothing outside Development or when no connection string is configured.
/// </summary>
public static class DevelopmentDatabase
{
    public static async Task PrepareDevelopmentDatabaseAsync(this WebApplication app)
    {
        var connectionString = app.Configuration.GetConnectionString(
            InfrastructureServiceExtensions.DatabaseConnectionStringName);

        if (!app.Environment.IsDevelopment() || string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<WorkLensDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }
}
