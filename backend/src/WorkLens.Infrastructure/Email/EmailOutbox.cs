using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Persistence.Demo;

namespace WorkLens.Infrastructure.Email;

/// <summary>Mails are stored first and then sent, so a mail server that is down loses nothing (NTF-02).</summary>
public sealed class EmailOutbox(WorkLensDbContext db, IOptions<EmailOptions> options, TimeProvider clock)
{
    public const int MaxAttempts = 6;
    private const int Batch = 20;

    // Older notifications stay in the app; switching mail on must not send months of them.
    private static readonly TimeSpan MailableFor = TimeSpan.FromDays(1);

    /// <summary>Adds a mail to the current unit of work; the caller saves.</summary>
    public void Add(string toAddress, string subject, string body)
    {
        // Test accounts have no mailbox, and each send would use up a mail server's quota.
        if (toAddress.EndsWith(DemoAccounts.Domain, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var line = subject.ReplaceLineEndings(" ");
        db.Set<EmailMessage>().Add(new EmailMessage { ToAddress = toAddress, Subject = line.Length > 250 ? line[..250] : line, Body = body, CreatedUtc = now, NextAttemptUtc = now });
    }

    public async Task QueueNotificationsAsync(CancellationToken cancellationToken = default)
    {
        var since = clock.GetUtcNow().UtcDateTime - MailableFor;
        await db.Set<Notification>().Where(entry => entry.EmailedUtc == null && entry.CreatedUtc < since)
            .ExecuteUpdateAsync(update => update.SetProperty(entry => entry.EmailedUtc, clock.GetUtcNow().UtcDateTime), cancellationToken);
        var pending = await db.Set<Notification>().Where(entry => entry.EmailedUtc == null)
            .OrderBy(entry => entry.CreatedUtc).Take(Batch).ToListAsync(cancellationToken);
        foreach (var entry in pending)
        {
            var address = await db.Employees.Where(employee => employee.Id == entry.EmployeeId && employee.IsActive)
                .Select(employee => employee.Email).FirstOrDefaultAsync(cancellationToken);
            if (address is not null)
            {
                Add(address, "WorkLens: " + entry.Title, $"{entry.Title}\n\n{options.Value.AppUrl}{entry.Link}");
            }

            entry.EmailedUtc = clock.GetUtcNow().UtcDateTime;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Sends what is due; a failure waits 1, 2, 4... minutes and is given up after the last attempt.</summary>
    public async Task SendDueAsync(Func<EmailMessage, CancellationToken, Task> send, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var due = await db.Set<EmailMessage>().Where(entry => entry.SentUtc == null && entry.Attempts < MaxAttempts && entry.NextAttemptUtc <= now)
            .OrderBy(entry => entry.CreatedUtc).Take(Batch).ToListAsync(cancellationToken);
        foreach (var message in due)
        {
            try
            {
                await send(message, cancellationToken);
                message.SentUtc = clock.GetUtcNow().UtcDateTime;
                message.Body = string.Empty;
                message.LastError = null;
            }
#pragma warning disable CA1031 // One bad mail must not stop the others; the reason is kept on the row.
            catch (Exception error) when (error is not OperationCanceledException)
#pragma warning restore CA1031
            {
                message.LastError = error.Message.Length > 500 ? error.Message[..500] : error.Message;
                message.NextAttemptUtc = now.AddMinutes(1 << message.Attempts);
            }

            message.Attempts++;
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
