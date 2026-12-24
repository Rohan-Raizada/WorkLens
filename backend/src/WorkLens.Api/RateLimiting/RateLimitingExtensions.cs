using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using WorkLens.Api.Authentication;
using WorkLens.Api.Errors;
using WorkLens.Shared;

namespace WorkLens.Api.RateLimiting;

/// <summary>
/// Sliding-window limits: login per network address, password change per signed-in user.
/// Counts are kept in memory, so they apply to each running instance separately.
/// </summary>
public static partial class RateLimitingExtensions
{
    private const int SegmentsPerWindow = 6;
    private const string UnknownPartition = "unknown";

    public static IServiceCollection AddWorkLensRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(RateLimitPolicies.Login, context => Window(
                context.Connection.RemoteIpAddress?.ToString(),
                RateLimitPolicies.LoginPermits,
                RateLimitPolicies.LoginWindow));
            options.AddPolicy(RateLimitPolicies.PasswordChange, context => Window(
                context.User.FindFirst(AuthConstants.SubjectClaim)?.Value,
                RateLimitPolicies.PasswordChangePermits,
                RateLimitPolicies.PasswordChangeWindow));
            options.OnRejected = RejectAsync;
        });

    private static RateLimitPartition<string> Window(string? partition, int permits, TimeSpan window) =>
        RateLimitPartition.GetSlidingWindowLimiter(
            partition ?? UnknownPartition,
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = window,
                SegmentsPerWindow = SegmentsPerWindow,
                QueueLimit = 0,
            });

    private static async ValueTask RejectAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        var policy = http.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

        // The sliding limiter gives no exact time, so report the whole window, which is never too short.
        var wait = string.Equals(policy, RateLimitPolicies.PasswordChange, StringComparison.Ordinal)
            ? RateLimitPolicies.PasswordChangeWindow
            : RateLimitPolicies.LoginWindow;
        http.Response.Headers.RetryAfter = ((int)wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);

        var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(RateLimitingExtensions));
        LogRejected(logger, policy);

        var entry = ErrorCatalog.Resolve(ErrorCodes.AuthRateLimited);
        var writer = http.RequestServices.GetRequiredService<ProblemDetailsWriter>();
        await writer.WriteAsync(http, new ProblemDescriptor(entry, entry.Detail), cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request refused by the {Policy} attempt limit.")]
    private static partial void LogRejected(ILogger logger, string? policy);
}
