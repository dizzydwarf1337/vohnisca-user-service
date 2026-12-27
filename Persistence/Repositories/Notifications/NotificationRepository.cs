using Domain.Interfaces.Notifications;
using Domain.Models.Notifications;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using Microsoft.EntityFrameworkCore;
using Persistence.Database;

namespace Persistence.Repositories.Notifications;

public class NotificationRepository : INotificationRepository
{
    private readonly VohniscaDbContext _context;

    public NotificationRepository(VohniscaDbContext context)
    {
        _context = context;
    }

    public IQueryable<Notification> GetAllEntities()
    {
        return _context.Notifications.AsQueryable();
    }

    public async Task<Option<Notification>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _context.Notifications
            .Include(n => n.User)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public async Task<Either<Error, Notification>> SaveAsync(Notification entity, CancellationToken cancellationToken)
    {
        await _context.Notifications.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<Either<Error, Notification>> UpdateAsync(Notification entity, CancellationToken cancellationToken)
    {
        _context.Notifications.Update(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<Either<Error, Unit>> DeleteAsync(Notification entity, CancellationToken cancellationToken)
    {
        _context.Notifications.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Default;
    }

    // At most one letter to a person in this time: what has come due since waits for the next one.
    private static readonly TimeSpan BetweenLetters = TimeSpan.FromMinutes(10);

    // Old news aren't mailed: not after the service has been down, nor once the letters are switched on.
    private static readonly TimeSpan WorthMailing = TimeSpan.FromDays(1);

    private static readonly TimeSpan Kept = TimeSpan.FromDays(90);

    public IQueryable<Notification> Of(Guid userId)
        => _context.Notifications.Where(n => n.UserId == userId && n.OnSite);

    public Task<bool> ReceiveAsync(Guid userId, NotificationRequest request, CancellationToken cancellationToken)
        => Locked(userId, false, async (settings, now) =>
        {
            if (await _context.NotificationEvents.AnyAsync(e => e.UserId == userId && e.EventId == request.EventId, cancellationToken))
                return true;
            _context.NotificationEvents.Add(new NotificationEvent(request.EventId, userId, now));

            var onSite = settings.OnSite(request.Code);
            var mail = request.Mail && settings.MailEnabled && settings.ByMail(request.Code);
            if (!onSite && !mail) return true;

            if (!await FoldAsync(userId, request, now, onSite, mail, cancellationToken))
                _context.Notifications.Add(Notification.Of(userId, request, now, onSite, mail));
            return true;
        }, cancellationToken);

    // Into one that is neither read nor mailed: the person would never learn of what is added after.
    private async Task<bool> FoldAsync(Guid userId, NotificationRequest request, DateTime now, bool onSite, bool mail, CancellationToken cancellationToken)
    {
        var anyArgs = NotificationKinds.IsCounted(request.Code);
        var open = _context.Notifications.Where(n => n.UserId == userId && !n.IsRead && n.MailedAt == null);
        var id = await open
            .Where(n => n.FoldUntil > now && n.OnSite == onSite && n.Code == request.Code && n.Link == request.Link
                && n.CampaignId == request.CampaignId && (anyArgs || n.Args == request.Args))
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => (Guid?)n.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (id is null) return false;

        // It may have been read since the line above, reading takes no lock: then it is no longer among the open ones.
        DateTime? due = mail ? now + Notification.MailAfter : null;
        return await open.Where(n => n.Id == id).ExecuteUpdateAsync(set => set
            .SetProperty(n => n.Count, n => n.Count + 1)
            .SetProperty(n => n.CreatedAt, now)
            .SetProperty(n => n.Args, request.Args)
            .SetProperty(n => n.ActorId, request.ActorId)
            .SetProperty(n => n.MailDueAt, n => due ?? n.MailDueAt), cancellationToken) == 1;
    }

    public Task MarkReadAsync(Guid userId, IReadOnlyCollection<Guid>? ids, DateTime? seenAt, CancellationToken cancellationToken)
    {
        var unread = Of(userId).Where(n => !n.IsRead);
        if (ids != null) unread = unread.Where(n => ids.Contains(n.Id));
        if (seenAt is { } seen) unread = unread.Where(n => n.CreatedAt <= seen);
        return unread.ExecuteUpdateAsync(set => set
            .SetProperty(n => n.IsRead, true)
            .SetProperty(n => n.ReadAt, DateTime.UtcNow)
            .SetProperty(n => n.MailDueAt, (DateTime?)null), cancellationToken);
    }

    public async Task<bool> MarkUnreadAsync(Guid userId, Guid id, CancellationToken cancellationToken)
        => await Of(userId).Where(n => n.Id == id).ExecuteUpdateAsync(set => set
            .SetProperty(n => n.IsRead, false)
            .SetProperty(n => n.ReadAt, (DateTime?)null), cancellationToken) == 1;

    public async Task<NotificationSettings> GetSettingsAsync(Guid userId, CancellationToken cancellationToken)
        => await _context.NotificationSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? new NotificationSettings(userId);

    public Task<NotificationSettings?> ChangeSettingsAsync(Guid userId, Action<NotificationSettings> change, CancellationToken cancellationToken)
        => Locked<NotificationSettings?>(userId, null, (settings, _) =>
        {
            change(settings);
            return Task.FromResult<NotificationSettings?>(settings);
        }, cancellationToken);

    public async Task<bool> UnsubscribeAsync(Guid mailKey, CancellationToken cancellationToken)
        => await _context.NotificationSettings.Where(s => s.MailKey == mailKey)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.MailEnabled, false), cancellationToken) == 1;

    public async Task<NotificationLetter?> ClaimLetterAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var now = DateTime.UtcNow;
            var next = await Due(now)
                .Where(n => !_context.NotificationSettings.Any(s => s.UserId == n.UserId && s.LastMailAt > now - BetweenLetters))
                .OrderBy(n => n.MailDueAt)
                .Select(n => n.UserId)
                .FirstOrDefaultAsync(cancellationToken);
            if (next is not { } userId) return null;
            // Null: read, switched off or taken by another instance meanwhile, and the person isn't found above again.
            if (await ClaimLetterAsync(userId, cancellationToken) is { } letter) return letter;
        }
    }

    private Task<NotificationLetter?> ClaimLetterAsync(Guid userId, CancellationToken cancellationToken)
        => Locked<NotificationLetter?>(userId, null, async (settings, now) =>
        {
            if (settings.LastMailAt > now - BetweenLetters) return null;

            var due = Due(now).Where(n => n.UserId == userId);
            var email = await _context.Users
                .Where(u => u.Id == userId && u.UserSettings.Status != UserStatus.Blocked && u.UserSettings.Status != UserStatus.Deleted)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(cancellationToken);
            var none = string.IsNullOrWhiteSpace(email) || !settings.MailEnabled;
            await due.Where(n => none || settings.MailOff.Contains(n.Code!))
                .ExecuteUpdateAsync(set => set.SetProperty(n => n.MailDueAt, (DateTime?)null), cancellationToken);

            // Marked before it is sent: stopped in between, the service loses the letter and doesn't send it twice.
            if (await due.ExecuteUpdateAsync(set => set.SetProperty(n => n.MailedAt, now), cancellationToken) == 0) return null;
            settings.LastMailAt = now;
            var items = await _context.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId && n.MailedAt == now)
                .OrderBy(n => n.CreatedAt)
                .ToListAsync(cancellationToken);
            return new NotificationLetter(userId, email!, settings.Language, settings.MailKey, items);
        }, cancellationToken);

    private IQueryable<Notification> Due(DateTime now)
        => _context.Notifications.Where(n => n.MailDueAt <= now && n.MailedAt == null && !n.IsRead && n.CreatedAt > now - WorthMailing);

    // Again, now that it has gone: the sending may have taken a while, and the time between letters is counted from it.
    public Task LetterSentAsync(NotificationLetter letter, CancellationToken cancellationToken)
        => _context.NotificationSettings.Where(s => s.UserId == letter.UserId)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.LastMailAt, DateTime.UtcNow), cancellationToken);

    public Task ReleaseLetterAsync(NotificationLetter letter, CancellationToken cancellationToken)
    {
        var ids = letter.Items.Select(n => n.Id).ToList();
        return _context.Notifications.Where(n => ids.Contains(n.Id))
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.MailedAt, (DateTime?)null), cancellationToken);
    }

    public async Task DeleteOldAsync(CancellationToken cancellationToken)
    {
        var before = DateTime.UtcNow - Kept;
        await _context.Notifications.Where(n => n.CreatedAt < before).ExecuteDeleteAsync(cancellationToken);
        await _context.NotificationEvents.Where(e => e.ReceivedAt < before).ExecuteDeleteAsync(cancellationToken);
    }

    // One change of a person's notifications at a time, or two events at once would make two rows of one. The time is taken under the
    // lock, so CreatedAt only grows for a person: MarkReadAsync relies on it. absent: the answer when there is no such person.
    private Task<T> Locked<T>(Guid userId, T absent, Func<NotificationSettings, DateTime, Task<T>> change, CancellationToken cancellationToken)
        => _context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            // The strategy may run it again from the start.
            _context.ChangeTracker.Clear();
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            // NO KEY: a plain FOR UPDATE would wait for every insert that refers to the user.
            var found = await _context.Database
                .SqlQuery<Guid>($"""SELECT "Id" AS "Value" FROM "Users" WHERE "Id" = {userId} FOR NO KEY UPDATE""")
                .ToListAsync(cancellationToken);
            if (found.Count == 0) return absent;

            var settings = await _context.NotificationSettings.FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
            if (settings is null) _context.NotificationSettings.Add(settings = new NotificationSettings(userId));
            var result = await change(settings, DateTime.UtcNow);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        });
}
