using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Work;

/// <summary>In-app notifications of one person (NTF).</summary>
public sealed class NotificationService(WorkLensDbContext db, TimeProvider clock) : INotificationService
{
    public async Task<NotificationList> ListAsync(Guid callerId, CancellationToken cancellationToken = default)
    {
        var mine = db.Set<Notification>().AsNoTracking().Where(entry => entry.EmployeeId == callerId);
        var unread = await mine.CountAsync(entry => entry.ReadUtc == null, cancellationToken);
        var items = await mine.OrderByDescending(entry => entry.CreatedUtc).Take(50)
            .Select(entry => new NotificationView(entry.Id, entry.Title, entry.Link, entry.CreatedUtc, entry.ReadUtc != null))
            .ToListAsync(cancellationToken);
        return new NotificationList(unread, items);
    }

    public async Task ReadAsync(Guid callerId, Guid? notificationId, CancellationToken cancellationToken = default)
    {
        var unread = await db.Set<Notification>()
            .Where(entry => entry.EmployeeId == callerId && entry.ReadUtc == null && (notificationId == null || entry.Id == notificationId))
            .ToListAsync(cancellationToken);
        unread.ForEach(entry => entry.ReadUtc = clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(cancellationToken);
    }
}
