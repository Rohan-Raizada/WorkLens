using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WorkLens.Api.Authentication;
using WorkLens.Api.Errors;
using WorkLens.Application.Authentication;
using WorkLens.Domain.Common;
using WorkLens.Shared;

namespace WorkLens.Api.Tests;

public class RefreshCookieTests
{
    /// <summary>AUTH-S20: a lost refresh race keeps the cookie, which the winning tab has just replaced.</summary>
    [Theory]
    [Trait("Scenario", "AUTH-S20")]
    [InlineData(ErrorCodes.AuthRefreshRace, false)]
    [InlineData(ErrorCodes.AuthRefreshInvalid, true)]
    public async Task Refresh_OnFailure_ClearsTheCookieOnlyWhenTheSessionIsOver(string errorCode, bool clearsCookie)
    {
        var context = new DefaultHttpContext();
        var problems = new ProblemDetailsWriter(Options.Create(new ErrorOptions()));
        var controller = new AuthenticationController(new FailingAuthentication(errorCode), new UnusedPasswordChange(), new Anonymous(), problems)
        {
            ControllerContext = new ControllerContext { HttpContext = context },
        };

        await controller.RefreshAsync(AuthConstants.ExpectedClientHeaderValue, CancellationToken.None);

        (context.Response.Headers.SetCookie.Count > 0).ShouldBe(clearsCookie);
    }

    private sealed class UnusedPasswordChange : IPasswordChangeService
    {
        public Task<Result<SessionTokenOutcome<RefreshResponse>>> ChangeAsync(Guid employeeId, ChangePasswordRequest request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class Anonymous : ICurrentUserContext
    {
        public Guid? UserId => null;

        public string? CorrelationId => null;

        public bool IsAuthenticated => false;
    }

    private sealed class FailingAuthentication(string errorCode) : IAuthenticationService
    {
        public Task<Result<SessionTokenOutcome<RefreshResponse>>> RefreshAsync(string? rawRefreshToken, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Failure<SessionTokenOutcome<RefreshResponse>>(new Error(errorCode, errorCode)));

        public Task<Result<SessionTokenOutcome<LoginResponse>>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<AuthenticatedUserResponse>> GetCurrentUserAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
