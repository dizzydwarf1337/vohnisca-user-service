using Application.Interfaces.Notifications;
using Domain.Models.Notifications;
using Domain.Models.Notifications.Enums;
using Domain.Models.Users.Enums;
using Microsoft.EntityFrameworkCore;
using Persistence.Database;

namespace Persistence.Notifications;

public class NotificationInbox(VohniscaDbContext db, TimeProvider time) : INotificationInbox
{
    // At most one letter to a person in this time: what has come due since waits for the next one.
    private static readonly TimeSpan BetweenLetters = TimeSpan.FromMinutes(10);

    // Old news aren't mailed: not after the service has been down, nor once the letters are switched on.
    private static readonly TimeSpan WorthMailing = TimeSpan.FromDays(1);

    private static readonly TimeSpan Kept = TimeSpan.FromDays(90);

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public Task<NotificationReceipt> ReceiveAsync(Guid userId, NotificationRequest request, CancellationToken cancellationToken)
        => Locked(userId, new NotificationReceipt(false), async (settings, now) =>
        {
            var nothing = new NotificationReceipt(true);
            if (await db.NotificationEvents.AnyAsync(e => e.UserId == userId && e.EventId == request.EventId, cancellationToken))
                return nothing;
            db.NotificationEvents.Add(new NotificationEvent(request.EventId, userId, now));

            var onSite = settings.OnSite(request.Code);
            var mail = request.Mail && settings.MailEnabled && settings.ByMail(request.Code);
            if (!onSite && !mail) return nothing;

            // A sender without a profile here: the news stays, without who made it.
            if (request.ActorId is { } actor && !await db.Users.AnyAsync(u => u.Id == actor, cancellationToken))
                request = request with { ActorId = null };

            if (await FoldAsync(userId, request, now, onSite, mail, cancellationToken) is not { } id)
            {
                var added = Notification.Of(userId, request, now, onSite, mail);
                db.Notifications.Add(added);
                await db.SaveChangesAsync(cancellationToken);
                id = added.Id;
            }
            if (!onSite) return nothing;
            // Before the lock is let go: another event folded in would hide that this one was the first.
            return new NotificationReceipt(true, await db.Notifications.AsNoTracking().Include(n => n.Actor).SingleAsync(n => n.Id == id, cancellationToken));
        }, cancellationToken);

    // Into one that is neither read nor mailed: the person would never learn of what is added after.
    private async Task<Guid?> FoldAsync(Guid userId, NotificationRequest request, DateTime now, bool onSite, bool mail, CancellationToken cancellationToken)
    {
        var anyArgs = NotificationKinds.IsCounted(request.Code);
        var open = db.Notifications.Where(n => n.UserId == userId && !n.IsRead && n.MailedAt == null);
        var id = await open
            .Where(n => n.FoldUntil > now && n.OnSite == onSite && n.Code == request.Code && n.Link == request.Link
                && n.CampaignId == request.CampaignId && (anyArgs || n.EventArgs == request.Args))
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => (Guid?)n.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (id is null) return null;

        // It may have been read since the line above, reading takes no lock: then it is no longer among the open ones.
        DateTime? due = mail ? now + Notification.MailAfter : null;
        var folded = await open.Where(n => n.Id == id).ExecuteUpdateAsync(set => set
            .SetProperty(n => n.Count, n => n.Count + 1)
            .SetProperty(n => n.CreatedAt, now)
            .SetProperty(n => n.EventArgs, request.Args)
            .SetProperty(n => n.ActorId, request.ActorId)
            .SetProperty(n => n.MailDueAt, n => due ?? n.MailDueAt), cancellationToken);
        return folded == 1 ? id : null;
    }

    public Task<NotificationSettings?> ChangeSettingsAsync(Guid userId, Action<NotificationSettings> change, CancellationToken cancellationToken)
        => Locked<NotificationSettings?>(userId, null, (settings, _) =>
        {
            change(settings);
            return Task.FromResult<NotificationSettings?>(settings);
        }, cancellationToken);

    public async Task<NotificationLetter?> ClaimLetterAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var now = Now;
            // Not a deleted account's, which Locked passes over: it would be found here again and again.
            var next = await Due(now)
                .Where(n => n.User!.UserSettings.Status != UserStatus.Deleted)
                .Where(n => !db.NotificationSettings.Any(s => s.UserId == n.UserId && s.LastMailAt > now - BetweenLetters))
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
            var person = await db.Users
                .Where(u => u.Id == userId && u.UserSettings.Status != UserStatus.Blocked && u.UserSettings.Status != UserStatus.Deleted)
                .Select(u => new { u.Email, u.UserSettings.Locale })
                .FirstOrDefaultAsync(cancellationToken);
            var none = string.IsNullOrWhiteSpace(person?.Email) || !settings.MailEnabled;
            await due.Where(n => none || settings.MailOff.Contains(n.Code!))
                .ExecuteUpdateAsync(set => set.SetProperty(n => n.MailDueAt, (DateTime?)null), cancellationToken);

            // Marked before it is sent: stopped in between, the service loses the letter and doesn't send it twice.
            if (await due.ExecuteUpdateAsync(set => set.SetProperty(n => n.MailedAt, now), cancellationToken) == 0) return null;
            settings.LastMailAt = now;
            var items = await db.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId && n.MailedAt == now)
                .OrderBy(n => n.CreatedAt)
                .ToListAsync(cancellationToken);
            return new NotificationLetter(userId, person!.Email, person.Locale, settings.MailKey, items);
        }, cancellationToken);

    private IQueryable<Notification> Due(DateTime now)
        => db.Notifications.Where(n => n.MailDueAt <= now && n.MailedAt == null && !n.IsRead && n.CreatedAt > now - WorthMailing);

    // Again, now that it has gone: the sending may have taken a while, and the time between letters is counted from it.
    public Task LetterSentAsync(NotificationLetter letter, CancellationToken cancellationToken)
    {
        var now = Now;
        return db.NotificationSettings.Where(s => s.UserId == letter.UserId)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.LastMailAt, now), cancellationToken);
    }

    public Task ReleaseLetterAsync(NotificationLetter letter, CancellationToken cancellationToken)
    {
        var ids = letter.Items.Select(n => n.Id).ToList();
        return db.Notifications.Where(n => ids.Contains(n.Id))
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.MailedAt, (DateTime?)null), cancellationToken);
    }

    public async Task DeleteOldAsync(CancellationToken cancellationToken)
    {
        var before = Now - Kept;
        await db.Notifications.Where(n => n.Kind == NotificationKind.Campaign && n.CreatedAt < before).ExecuteDeleteAsync(cancellationToken);
        await db.NotificationEvents.Where(e => e.ReceivedAt < before).ExecuteDeleteAsync(cancellationToken);
    }

    // One change of a person's notifications at a time, or two events at once would make two rows of one. absent: the answer
    // when there is no such person, or their account is deleted and only its row is left.
    private Task<T> Locked<T>(Guid userId, T absent, Func<NotificationSettings, DateTime, Task<T>> change, CancellationToken cancellationToken)
        => db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            // The strategy may run it again from the start.
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            // NO KEY: a plain FOR UPDATE would wait for every insert that refers to the user.
            var found = await db.Database
                .SqlQuery<Guid>($"""SELECT "Id" AS "Value" FROM "Users" WHERE "Id" = {userId} AND "UserSettings_Status" <> {(int)UserStatus.Deleted} FOR NO KEY UPDATE""")
                .ToListAsync(cancellationToken);
            if (found.Count == 0) return absent;

            var settings = await db.NotificationSettings.FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
            if (settings is null) db.NotificationSettings.Add(settings = new NotificationSettings(userId));
            var result = await change(settings, Now);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        });
}
