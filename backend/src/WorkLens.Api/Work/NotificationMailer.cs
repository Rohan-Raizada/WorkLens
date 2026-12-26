using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Email;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Api.Work;

/// <summary>Mails notifications that have not been mailed yet; a failure is retried on the next round.</summary>
public sealed partial class NotificationMailer(IServiceScopeFactory scopes, IOptions<EmailOptions> options, TimeProvider clock, ILogger<NotificationMailer> logger)
    : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.SmtpHost) || string.IsNullOrWhiteSpace(settings.From))
        {
            return;
        }

        using var timer = new PeriodicTimer(Pause);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SendPendingAsync(settings, stoppingToken);
            }
            catch (Exception error) when (error is SmtpException or DbUpdateException or InvalidOperationException)
            {
                LogFailed(logger, error);
            }
        }
    }

    private async Task SendPendingAsync(EmailOptions settings, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var since = clock.GetUtcNow().UtcDateTime.AddDays(-1);
        var pending = await db.Set<Notification>()
            .Where(entry => entry.EmailedUtc == null && entry.CreatedUtc >= since)
            .OrderBy(entry => entry.CreatedUtc).Take(20).ToListAsync(cancellationToken);
#pragma warning disable S5332 // TLS is on unless a local test server is configured without it.
        using var client = new SmtpClient(settings.SmtpHost, settings.SmtpPort) { EnableSsl = settings.UseTls };
#pragma warning restore S5332
        if (!string.IsNullOrEmpty(settings.User))
        {
            client.Credentials = new NetworkCredential(settings.User, settings.Password);
        }

        foreach (var entry in pending)
        {
            var address = await db.Employees.Where(employee => employee.Id == entry.EmployeeId && employee.IsActive)
                .Select(employee => employee.Email).FirstOrDefaultAsync(cancellationToken);
            if (address is not null)
            {
                using var message = new MailMessage(settings.From!, address, "WorkLens: " + entry.Title.ReplaceLineEndings(" "), $"{entry.Title}\n\n{settings.AppUrl}{entry.Link}");
                await client.SendMailAsync(message, cancellationToken);
            }

            entry.EmailedUtc = clock.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sending notification mails failed.")]
    private static partial void LogFailed(ILogger logger, Exception error);
}
