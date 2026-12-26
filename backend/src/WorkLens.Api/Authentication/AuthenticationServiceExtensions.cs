using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using WorkLens.Api.Work;
using WorkLens.Application.ActivityTypes;
using WorkLens.Application.Authentication;
using WorkLens.Application.BlockerTypes;
using WorkLens.Application.Calendar;
using WorkLens.Application.Categories;
using WorkLens.Application.Employees;
using WorkLens.Application.LeaveTypes;
using WorkLens.Application.Offices;
using WorkLens.Application.Projects;
using WorkLens.Application.Roles;
using WorkLens.Application.Settings;
using WorkLens.Application.Teams;
using WorkLens.Infrastructure.ActivityTypes;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.BlockerTypes;
using WorkLens.Infrastructure.Calendar;
using WorkLens.Infrastructure.Categories;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.LeaveTypes;
using WorkLens.Infrastructure.Offices;
using WorkLens.Infrastructure.Projects;
using WorkLens.Infrastructure.Roles;
using WorkLens.Infrastructure.Settings;
using WorkLens.Infrastructure.Teams;

namespace WorkLens.Api.Authentication;

/// <summary>Registers JWT Bearer authentication, cookie/token options, permission policies, and auth services.</summary>
public static class AuthenticationServiceExtensions
{
    private const int MinimumSigningKeyBytes = 32;

    public static IServiceCollection AddWorkLensAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        bool allowTemporaryKey)
    {
        var jwtOptions = BuildJwtOptions(configuration);
        var signingKeyBytes = ResolveSigningKeyBytes(jwtOptions.SigningKey, allowTemporaryKey);
        jwtOptions.SigningKey = Convert.ToBase64String(signingKeyBytes);

        services.AddMemoryCache();
        services.Configure<JwtOptions>(target => CopyJwtOptions(jwtOptions, target));
        services.Configure<AuthOptions>(auth => BindAuthOptions(configuration, auth));
        services.AddSingleton<IAccessTokenGenerator, JwtAccessTokenGenerator>();
        services.AddScoped<IPermissionLookup, PermissionLookup>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IPasswordChangeService, PasswordChangeService>();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, SessionProblemResultHandler>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<AccountAccess>();
        services.AddScoped<IOfficeService, OfficeService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IActivityTypeService, ActivityTypeService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<ILeaveTypeService, LeaveTypeService>();
        services.AddScoped<IBlockerTypeService, BlockerTypeService>();
        services.AddScoped<IWeekOffService, WeekOffService>();
        services.AddScoped<IHolidayService, HolidayService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<ITeamMemberService, TeamMemberService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IEmployeeScope, EmployeeScope>();
        services.AddScoped<ProjectAccess>();
        services.AddDailyWork(configuration);
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IProjectMemberService, ProjectMemberService>();
        services.AddScoped<IProjectLifecycleService, ProjectLifecycleService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IEmployeeLifecycleService, EmployeeLifecycleService>();
        services.AddScoped<IEmployeeAssignmentService, EmployeeAssignmentService>();

        ConfigureJwtBearer(services, jwtOptions, signingKeyBytes);
        services.AddAuthorization();

        return services;
    }

    private static void ConfigureJwtBearer(
        IServiceCollection services,
        JwtOptions jwt,
        byte[] signingKeyBytes)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });
    }

    private static JwtOptions BuildJwtOptions(IConfiguration configuration)
    {
        var target = new JwtOptions();
        var section = configuration.GetSection(JwtOptions.SectionName);

        var issuer = section[nameof(JwtOptions.Issuer)];
        if (!string.IsNullOrWhiteSpace(issuer))
        {
            target.Issuer = issuer;
        }

        var audience = section[nameof(JwtOptions.Audience)];
        if (!string.IsNullOrWhiteSpace(audience))
        {
            target.Audience = audience;
        }

        target.SigningKey = section[nameof(JwtOptions.SigningKey)] ?? string.Empty;
        target.AccessTokenMinutes = ReadPositiveInt(section, nameof(JwtOptions.AccessTokenMinutes), target.AccessTokenMinutes);
        return target;
    }

    private static void CopyJwtOptions(JwtOptions source, JwtOptions target)
    {
        target.Issuer = source.Issuer;
        target.Audience = source.Audience;
        target.SigningKey = source.SigningKey;
        target.AccessTokenMinutes = source.AccessTokenMinutes;
    }

    private static void BindAuthOptions(IConfiguration configuration, AuthOptions target)
    {
        var section = configuration.GetSection(AuthOptions.SectionName);
        target.RefreshIdleDays = ReadPositiveInt(section, nameof(AuthOptions.RefreshIdleDays), target.RefreshIdleDays);
        target.RefreshAbsoluteDays = ReadPositiveInt(section, nameof(AuthOptions.RefreshAbsoluteDays), target.RefreshAbsoluteDays);
        target.RefreshRaceGraceSeconds = ReadPositiveInt(section, nameof(AuthOptions.RefreshRaceGraceSeconds), target.RefreshRaceGraceSeconds);
        target.PermissionCacheSeconds = ReadPositiveInt(section, nameof(AuthOptions.PermissionCacheSeconds), target.PermissionCacheSeconds);
        target.MaxFailedLoginAttempts = ReadPositiveInt(section, nameof(AuthOptions.MaxFailedLoginAttempts), target.MaxFailedLoginAttempts);
        target.LockoutMinutes = ReadPositiveInt(section, nameof(AuthOptions.LockoutMinutes), target.LockoutMinutes);
    }

    private static byte[] ResolveSigningKeyBytes(string configuredKey, bool allowTemporaryKey)
    {
        if (!string.IsNullOrWhiteSpace(configuredKey) && Encoding.UTF8.GetByteCount(configuredKey) >= MinimumSigningKeyBytes)
        {
            return Encoding.UTF8.GetBytes(configuredKey);
        }

        if (!allowTemporaryKey)
        {
            throw new InvalidOperationException(
                $"Auth:Jwt:SigningKey must be set to at least {MinimumSigningKeyBytes} bytes.");
        }

        // A temporary key lets an unconfigured Development run boot without committing secrets.
        return RandomNumberGenerator.GetBytes(MinimumSigningKeyBytes);
    }

    private static int ReadPositiveInt(IConfigurationSection section, string key, int fallback)
    {
        return int.TryParse(section[key], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > 0
            ? parsed
            : fallback;
    }
}
