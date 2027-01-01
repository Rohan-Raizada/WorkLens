#pragma warning disable MA0048 // The two requests belong to this service.
namespace WorkLens.Application.Authentication;

public sealed record ForgotPasswordRequest(string? Email);

public sealed record ResetPasswordRequest(string? Token, string? NewPassword);

/// <summary>Choosing a new password through a mailed link (AUTH-03).</summary>
public interface IPasswordResetService
{
    /// <summary>Mails a link when the address belongs to an active account; says nothing either way.</summary>
    Task RequestAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);

    Task ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}
