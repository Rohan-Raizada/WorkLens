using WorkLens.Shared;

namespace WorkLens.Application.Authentication;

/// <summary>Replaces the signed-in user's password and starts a fresh session (AUTH-04).</summary>
public interface IPasswordChangeService
{
    Task<Result<SessionTokenOutcome<RefreshResponse>>> ChangeAsync(
        Guid employeeId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);
}
