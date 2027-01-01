namespace WorkLens.Domain.Common;

/// <summary>Provides the current authenticated user and request correlation identifier to persistence interceptors.</summary>
public interface ICurrentUserContext
{
    Guid? UserId { get; }

    string? CorrelationId { get; }

    bool IsAuthenticated { get; }
}
