using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Email;

namespace WorkLens.Api.Work;

/// <summary>Every half minute, queues mails for new notifications and sends what is due.</summary>
public sealed partial class NotificationMailer(IServiceScopeFactory scopes, IOptions<EmailOptions> options, ILogger<NotificationMailer> logger)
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
                await RunOnceAsync(settings, stoppingToken);
            }
            catch (Exception error) when (error is DbUpdateException or InvalidOperationException)
            {
                LogFailed(logger, error);
            }
        }
    }

    private async Task RunOnceAsync(EmailOptions settings, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var queue = scope.ServiceProvider.GetRequiredService<EmailOutbox>();
        await queue.QueueNotificationsAsync(cancellationToken);
#pragma warning disable S5332 // TLS is on unless a local test server is configured without it.
        using var client = new SmtpClient(settings.SmtpHost, settings.SmtpPort) { EnableSsl = settings.UseTls };
#pragma warning restore S5332
        if (!string.IsNullOrEmpty(settings.User))
        {
            client.Credentials = new NetworkCredential(settings.User, settings.Password);
        }

        await queue.SendDueAsync((message, token) => SendAsync(client, settings.From!, message, token), cancellationToken);
    }

    private static async Task SendAsync(SmtpClient client, string from, EmailMessage message, CancellationToken cancellationToken)
    {
        using var mail = new MailMessage(from, message.ToAddress, message.Subject, message.Body);
        await client.SendMailAsync(mail, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sending mails failed.")]
    private static partial void LogFailed(ILogger logger, Exception error);
}
