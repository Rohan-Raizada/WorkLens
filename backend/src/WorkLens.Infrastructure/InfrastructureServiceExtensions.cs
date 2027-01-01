using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkLens.Application.Security;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Persistence.Demo;
using WorkLens.Infrastructure.Security;

namespace WorkLens.Infrastructure;

/// <summary>Registers EF Core persistence, audit interception, password hashing, and database seeding.</summary>
public static class InfrastructureServiceExtensions
{
    public const string DatabaseConnectionStringName = "WorkLensDatabase";

    /// <summary>Oldest MySQL server the generated SQL must run on. Fixed so that tooling needs no live server.</summary>
    private static readonly MySqlServerVersion MinimumServerVersion = new(new Version(8, 0, 36));

    public static IServiceCollection AddWorkLensInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(configuration[AppClock.SettingName] ?? AppClock.DefaultZoneId);
        services.AddSingleton<TimeProvider>(new AppClock(zone));
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.Configure<DatabaseSeedOptions>(seedOptions => BindSeedOptions(configuration, seedOptions));
        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddScoped<DatabaseSeeder>();
        services.AddScoped<DemoDataSeeder>();

        services.AddDbContext<WorkLensDbContext>((serviceProvider, options) =>
        {
            UseWorkLensMySql(options, configuration.GetConnectionString(DatabaseConnectionStringName));
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>());
        });

        return services;
    }

    private static void UseWorkLensMySql(DbContextOptionsBuilder options, string? connectionString)
    {
        // Requests that never query (and test hosts) must work without a configured database.
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            options.UseMySql(MinimumServerVersion);
            return;
        }

        options.UseMySql(connectionString, MinimumServerVersion);
    }

    private static void BindSeedOptions(IConfiguration configuration, DatabaseSeedOptions seedOptions)
    {
        var section = configuration.GetSection(DatabaseSeedOptions.SectionName);
        seedOptions.AdminEmail = section[nameof(DatabaseSeedOptions.AdminEmail)];
        seedOptions.AdminPassword = section[nameof(DatabaseSeedOptions.AdminPassword)];
        seedOptions.DemoData = bool.TryParse(section[nameof(DatabaseSeedOptions.DemoData)], out var demo) && demo;
        seedOptions.DemoPassword = section[nameof(DatabaseSeedOptions.DemoPassword)];

        var displayName = section[nameof(DatabaseSeedOptions.AdminDisplayName)];
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            seedOptions.AdminDisplayName = displayName;
        }

        var employeeCode = section[nameof(DatabaseSeedOptions.AdminEmployeeCode)];
        if (!string.IsNullOrWhiteSpace(employeeCode))
        {
            seedOptions.AdminEmployeeCode = employeeCode;
        }
    }
}
