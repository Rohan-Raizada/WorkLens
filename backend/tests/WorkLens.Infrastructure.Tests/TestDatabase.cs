using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using WorkLens.Domain.Common;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Tests;

/// <summary>
/// A real MySQL database that is dropped, migrated and seeded once per test run.
/// Uses the test connection string if one is set. Otherwise it takes the application's own connection
/// string and adds _test to the database name. Both come from the environment or backend/.env.
/// </summary>
public sealed class TestDatabase : IAsyncLifetime
{
    public const string AdminEmail = "admin@worklens.test";

    private const string SettingName = "ConnectionStrings__WorkLensTestDatabase";
    private const string ApplicationSettingName = "ConnectionStrings__WorkLensDatabase";
    private const string RequiredSuffix = "_test";

    private ServiceProvider? _services;

    public async Task InitializeAsync()
    {
        _services = BuildServices(ReadConnectionString());
        await using var scope = CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>().Database;
        await database.EnsureDeletedAsync();
        await database.MigrateAsync();
        await SeedAsync();
    }

    public async Task DisposeAsync()
    {
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }
    }

    public AsyncServiceScope CreateScope() =>
        (_services ?? throw new InvalidOperationException("The test database is not initialised.")).CreateAsyncScope();

    public async Task SeedAsync()
    {
        await using var scope = CreateScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }

    private static ServiceProvider BuildServices(string connectionString)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                [$"ConnectionStrings:{InfrastructureServiceExtensions.DatabaseConnectionStringName}"] = connectionString,
                ["Seed:AdminEmail"] = AdminEmail,
                ["Seed:AdminPassword"] = $"Aa1!{Guid.NewGuid():N}",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserContext, AnonymousUserContext>();
        services.AddWorkLensInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    private static string ReadConnectionString()
    {
        var connectionString = ReadSetting(SettingName) ?? DeriveFromApplicationSetting();

        // The database is dropped before every run, so refuse anything that is not clearly a test database.
        var databaseName = new MySqlConnectionStringBuilder(connectionString).Database;
        return databaseName.EndsWith(RequiredSuffix, StringComparison.OrdinalIgnoreCase)
            ? connectionString
            : throw new InvalidOperationException($"{SettingName} must name a database ending in {RequiredSuffix}.");
    }

    private static string DeriveFromApplicationSetting()
    {
        var applicationSetting = ReadSetting(ApplicationSettingName)
            ?? throw new InvalidOperationException(
                $"Set {ApplicationSettingName} in backend/.env or the environment. See README, 'Local database'.");

        var builder = new MySqlConnectionStringBuilder(applicationSetting);
        builder.Database += RequiredSuffix;
        return builder.ConnectionString;
    }

    private static string? ReadSetting(string name) =>
        Environment.GetEnvironmentVariable(name) ?? ReadFromEnvFile(name);

    private static string? ReadFromEnvFile(string name)
    {
        var prefix = name + "=";
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var path = Path.Combine(folder.FullName, ".env");
            if (File.Exists(path))
            {
                return File.ReadLines(path)
                    .FirstOrDefault(line => line.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..]
                    .Trim().Trim('"');
            }
        }

        return null;
    }

    private sealed class AnonymousUserContext : ICurrentUserContext
    {
        public Guid? UserId => null;

        public string? CorrelationId => null;

        public bool IsAuthenticated => false;
    }
}
