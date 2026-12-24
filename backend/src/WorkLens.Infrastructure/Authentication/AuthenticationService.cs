using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Application.Security;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Authentication;

/// <summary>Implements email/password login with lockout, timing equalization, rotating refresh cookies, and logout.</summary>
public sealed class AuthenticationService(
    WorkLensDbContext dbContext,
    IPasswordHasher passwordHasher,
    IAccessTokenGenerator accessTokenGenerator,
    IPermissionLookup permissionLookup,
    TimeProvider timeProvider,
    IOptions<AuthOptions> options) : IAuthenticationService
{
    private readonly string _dummyPasswordHash = passwordHasher.HashPassword("WorkLens-Timing-Equalizer-Value!");

    public async Task<Result<SessionTokenOutcome<LoginResponse>>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var validated = LoginInputValidator.ValidateAndNormalize(request);
        if (validated.IsFailure)
        {
            return Result.Failure<SessionTokenOutcome<LoginResponse>>(validated.Error);
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var employee = await dbContext.Employees
            .FirstOrDefaultAsync(existing => existing.Email == validated.Value.Email, cancellationToken);

        var hashToCheck = employee?.PasswordHash ?? _dummyPasswordHash;
        var passwordMatches = passwordHasher.VerifyPassword(validated.Value.Password, hashToCheck);

        if (employee is null || !employee.IsActive || IsLockedOut(employee, nowUtc) || !passwordMatches)
        {
            await RecordFailedAttemptAsync(employee, nowUtc, cancellationToken);
            return FailureFromCode<SessionTokenOutcome<LoginResponse>>(ErrorCodes.AuthInvalidCredentials);
        }

        ResetLockout(employee);
        var familyId = Guid.CreateVersion7();
        var (createdRefreshToken, rawRefreshToken) = CreateRefreshTokenRow(employee.Id, familyId, nowUtc, nowUtc.AddDays(options.Value.RefreshAbsoluteDays));
        await dbContext.SaveChangesAsync(cancellationToken);

        permissionLookup.InvalidateEmployee(employee.Id);
        var snapshot = await permissionLookup.GetAccessSnapshotAsync(employee.Id, cancellationToken);
        var accessToken = accessTokenGenerator.GenerateAccessToken(BuildClaims(employee, familyId));
        var response = BuildLoginResponse(employee, snapshot, accessToken);

        return Result.Success(new SessionTokenOutcome<LoginResponse>(response, rawRefreshToken, createdRefreshToken.ExpiresUtc));
    }

    public async Task<Result<SessionTokenOutcome<RefreshResponse>>> RefreshAsync(
        string? rawRefreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return FailureFromCode<SessionTokenOutcome<RefreshResponse>>(ErrorCodes.AuthRefreshInvalid);
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var tokenHash = RefreshTokenHashHelper.HashToken(rawRefreshToken);
        var storedToken = await dbContext.RefreshTokens
            .Include(existing => existing.Employee)
            .FirstOrDefaultAsync(existing => existing.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            return FailureFromCode<SessionTokenOutcome<RefreshResponse>>(ErrorCodes.AuthRefreshInvalid);
        }

        if (storedToken.ReplacedByTokenId.HasValue && storedToken.RevokedUtc.HasValue)
        {
            return await HandleReusedTokenAsync(storedToken, nowUtc, cancellationToken);
        }

        if (storedToken.RevokedUtc.HasValue || storedToken.ExpiresUtc <= nowUtc || !storedToken.Employee.IsActive)
        {
            return FailureFromCode<SessionTokenOutcome<RefreshResponse>>(ErrorCodes.AuthRefreshInvalid);
        }

        return await RotateAsync(storedToken, nowUtc, cancellationToken);
    }

    private async Task<Result<SessionTokenOutcome<RefreshResponse>>> RotateAsync(
        RefreshToken storedToken,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var sessionEndsUtc = await ReadSessionEndAsync(storedToken.FamilyId, cancellationToken);
        if (sessionEndsUtc <= nowUtc)
        {
            return FailureFromCode<SessionTokenOutcome<RefreshResponse>>(ErrorCodes.AuthRefreshInvalid);
        }

        var (newRawToken, newExpiresUtc) = RotateToken(storedToken, nowUtc, sessionEndsUtc);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another request rotated this token first; nothing from this one was saved.
            return FailureFromCode<SessionTokenOutcome<RefreshResponse>>(ErrorCodes.AuthRefreshRace);
        }

        var payload = new RefreshResponse
        {
            AccessToken = accessTokenGenerator.GenerateAccessToken(BuildClaims(storedToken.Employee, storedToken.FamilyId)),
            ExpiresIn = accessTokenGenerator.AccessTokenLifetimeSeconds,
        };

        return Result.Success(new SessionTokenOutcome<RefreshResponse>(payload, newRawToken, newExpiresUtc));
    }

    private async Task<DateTime> ReadSessionEndAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var signedInUtc = await dbContext.RefreshTokens
            .Where(token => token.FamilyId == familyId)
            .MinAsync(token => token.CreatedUtc, cancellationToken);
        return signedInUtc.AddDays(options.Value.RefreshAbsoluteDays);
    }

    public async Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return;
        }

        var tokenHash = RefreshTokenHashHelper.HashToken(rawRefreshToken);
        var storedToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(existing => existing.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            return;
        }

        await RevokeFamilyAsync(storedToken.FamilyId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
    }

    public async Task<Result<AuthenticatedUserResponse>> GetCurrentUserAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        var employee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == employeeId && existing.IsActive, cancellationToken);

        if (employee is null)
        {
            return FailureFromCode<AuthenticatedUserResponse>(ErrorCodes.Unauthorized);
        }

        var snapshot = await permissionLookup.GetAccessSnapshotAsync(employeeId, cancellationToken);
        var permissions = snapshot?.Permissions.Order(StringComparer.Ordinal).ToList() ?? [];

        return Result.Success(new AuthenticatedUserResponse
        {
            Id = employee.Id,
            DisplayName = employee.DisplayName,
            Email = employee.Email,
            Permissions = permissions,
            MustChangePassword = employee.MustChangePassword,
        });
    }

    private async Task RecordFailedAttemptAsync(Employee? employee, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (employee is null || !employee.IsActive || IsLockedOut(employee, nowUtc))
        {
            return;
        }

        await FailedAttempts.RecordAsync(dbContext, employee.Id, nowUtc, options.Value, cancellationToken);
    }

    private async Task<Result<SessionTokenOutcome<RefreshResponse>>> HandleReusedTokenAsync(
        RefreshToken storedToken,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var age = nowUtc - storedToken.RevokedUtc!.Value;
        if (age <= TimeSpan.FromSeconds(options.Value.RefreshRaceGraceSeconds))
        {
            return FailureFromCode<SessionTokenOutcome<RefreshResponse>>(ErrorCodes.AuthRefreshRace);
        }

        await RevokeFamilyAsync(storedToken.FamilyId, nowUtc, cancellationToken);
        return FailureFromCode<SessionTokenOutcome<RefreshResponse>>(ErrorCodes.AuthRefreshReused);
    }

    private async Task RevokeFamilyAsync(Guid familyId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var activeFamilyTokens = await dbContext.RefreshTokens
            .Where(token => token.FamilyId == familyId && token.RevokedUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeFamilyTokens)
        {
            token.RevokedUtc = nowUtc;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private (string RawToken, DateTime ExpiresUtc) RotateToken(RefreshToken previousToken, DateTime nowUtc, DateTime sessionEndsUtc)
    {
        var (replacement, newRawToken) = CreateRefreshTokenRow(previousToken.EmployeeId, previousToken.FamilyId, nowUtc, sessionEndsUtc);
        previousToken.RevokedUtc = nowUtc;
        previousToken.ReplacedByTokenId = replacement.Id;
        return (newRawToken, replacement.ExpiresUtc);
    }

    private (RefreshToken Token, string RawToken) CreateRefreshTokenRow(Guid employeeId, Guid familyId, DateTime nowUtc, DateTime sessionEndsUtc)
    {
        var rawToken = RefreshTokenHashHelper.GenerateRawToken();
        var idleExpiresUtc = nowUtc.AddDays(options.Value.RefreshIdleDays);

        var token = new RefreshToken
        {
            EmployeeId = employeeId,
            FamilyId = familyId,
            TokenHash = RefreshTokenHashHelper.HashToken(rawToken),
            CreatedUtc = nowUtc,
            ExpiresUtc = idleExpiresUtc < sessionEndsUtc ? idleExpiresUtc : sessionEndsUtc,
        };

        dbContext.RefreshTokens.Add(token);
        return (token, rawToken);
    }

    private LoginResponse BuildLoginResponse(Employee employee, EmployeeAccessSnapshot? snapshot, string accessToken)
    {
        var permissions = snapshot?.Permissions.Order(StringComparer.Ordinal).ToList() ?? [];
        return new LoginResponse
        {
            AccessToken = accessToken,
            ExpiresIn = accessTokenGenerator.AccessTokenLifetimeSeconds,
            User = new AuthenticatedUserResponse
            {
                Id = employee.Id,
                DisplayName = employee.DisplayName,
                Email = employee.Email,
                Permissions = permissions,
                MustChangePassword = employee.MustChangePassword,
            },
        };
    }

    private static AccessTokenClaims BuildClaims(Employee employee, Guid familyId) => new()
    {
        EmployeeId = employee.Id,
        SessionFamilyId = familyId,
        PermissionVersion = employee.PermissionVersion,
        MustChangePassword = employee.MustChangePassword,
    };

    private static bool IsLockedOut(Employee employee, DateTime nowUtc)
    {
        return employee.LockedOutUntilUtc.HasValue && employee.LockedOutUntilUtc.Value > nowUtc;
    }

    private static void ResetLockout(Employee employee)
    {
        employee.FailedLoginCount = 0;
        employee.LockedOutUntilUtc = null;
    }

    private static Result<TValue> FailureFromCode<TValue>(string errorCode)
    {
        var entry = ErrorCatalog.Resolve(errorCode);
        return Result.Failure<TValue>(new Error(entry.Code, entry.MessageKey));
    }
}
