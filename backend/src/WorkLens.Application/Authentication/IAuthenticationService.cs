using WorkLens.Shared;

namespace WorkLens.Application.Authentication;

/// <summary>Application service handling email/password login, refresh rotation, logout, and current-user lookup.</summary>
public interface IAuthenticationService
{
    Task<Result<SessionTokenOutcome<LoginResponse>>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<SessionTokenOutcome<RefreshResponse>>> RefreshAsync(
        string? rawRefreshToken,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken = default);

    Task<Result<AuthenticatedUserResponse>> GetCurrentUserAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default);
}
