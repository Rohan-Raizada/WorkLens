using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkLens.Application.Security;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Security;

namespace WorkLens.Infrastructure;

/// <summary>Registers EF Core persistence, audit interception, password hashing, and database seeding.</summary>
public static class InfrastructureServiceExtensions
{
    public const string DatabaseConnectionStringName = "WorkLensDatabase";

    public static IServiceCollection AddWorkLensInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.Configure<DatabaseSeedOptions>(seedOptions => BindSeedOptions(configuration, seedOptions));
        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddScoped<DatabaseSeeder>();

        services.AddDbContext<WorkLensDbContext>((serviceProvider, options) =>
        {
            var connectionString = configuration.GetConnectionString(DatabaseConnectionStringName);
            options.UseSqlServer(connectionString);
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>());
        });

        return services;
    }

    private static void BindSeedOptions(IConfiguration configuration, DatabaseSeedOptions seedOptions)
    {
        var section = configuration.GetSection(DatabaseSeedOptions.SectionName);
        seedOptions.AdminEmail = section[nameof(DatabaseSeedOptions.AdminEmail)];
        seedOptions.AdminPassword = section[nameof(DatabaseSeedOptions.AdminPassword)];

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
