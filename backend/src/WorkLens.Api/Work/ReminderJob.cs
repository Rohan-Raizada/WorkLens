using Microsoft.EntityFrameworkCore;
using WorkLens.Infrastructure.Work;

namespace WorkLens.Api.Work;

/// <summary>Runs the timed reminders once an hour.</summary>
public sealed partial class ReminderJob(IServiceScopeFactory scopes, ILogger<ReminderJob> logger) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Pause);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var reminders = scope.ServiceProvider.GetRequiredService<ReminderService>();
                await reminders.EscalateBlockersAsync(stoppingToken);
                await reminders.RemindMissingLogsAsync(stoppingToken);
            }
            catch (Exception error) when (error is DbUpdateException or InvalidOperationException)
            {
                LogFailed(logger, error);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sending reminders failed.")]
    private static partial void LogFailed(ILogger logger, Exception error);
}
