using System.Security.Claims;
using WorkLens.Api.Errors;
using WorkLens.Domain.Common;

namespace WorkLens.Api.Security;

/// <summary>Reads the current authenticated employee ID and correlation ID from the active HTTP request.</summary>
public sealed class HttpCurrentUserContext(IHttpContextAccessor httpContextAccessor) : ICurrentUserContext
{
    private const string SubjectClaimType = "sub";

    public Guid? UserId
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            var rawId = user?.FindFirstValue(SubjectClaimType) ?? user?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(rawId, out var userId) ? userId : null;
        }
    }

    public string? CorrelationId
    {
        get
        {
            var context = httpContextAccessor.HttpContext;
            return context is null ? null : CorrelationIdMiddleware.GetCurrent(context);
        }
    }

    public bool IsAuthenticated => httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;
}
