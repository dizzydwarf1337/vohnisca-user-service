using Application.Core.Schedule;
using Application.Core.Storage;
using Application.Events;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Application.Interfaces.Storage;
using Domain.Models.Users.Enums;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Users.DeleteUserData;

public class DeleteUserDataCommandHandler(IUserData data, IPublishEndpoint publishEndpoint, IUserNotifier notifier, IBlobStorage blobStorage)
    : IRequestHandler<DeleteUserDataCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(DeleteUserDataCommand command, CancellationToken cancellationToken)
    {
        var id = command.UserId;
        var user = await data.Users.Include(u => u.Friends).ThenInclude(f => f.Friends.Where(x => x.Id == id))
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null || user.UserSettings.Status == UserStatus.Deleted)
            return Unit.Default;

        var picture = user.ProfilePicturePath;
        var friends = user.Friends.ToList();
        foreach (var friend in friends)
        {
            user.RemoveFriend(friend);
            await publishEndpoint.Publish(new FriendRemovedEvent(id, friend.Id), cancellationToken);
        }
        user.Delete();
        data.FriendRequests.RemoveRange(await data.FriendRequests.Where(r => r.SentBy == id || r.SentTo == id).ToListAsync(cancellationToken));
        data.Notifications.RemoveRange(await data.Notifications.Where(n => n.UserId == id || n.ActorId == id).ToListAsync(cancellationToken));
        // The row of the user stays, and with it what would go by a foreign key.
        data.NotificationSettings.RemoveRange(await data.NotificationSettings.Where(s => s.UserId == id).ToListAsync(cancellationToken));
        data.NotificationEvents.RemoveRange(await data.NotificationEvents.Where(e => e.UserId == id).ToListAsync(cancellationToken));
        data.UserBlocks.RemoveRange(await data.UserBlocks.Where(b => b.BlockerId == id || b.BlockedId == id).ToListAsync(cancellationToken));
        // What they thought of others goes too: nobody is left to take it back.
        data.UserVotes.RemoveRange(await data.UserVotes.Where(v => v.VoterId == id || v.TargetId == id).ToListAsync(cancellationToken));
        data.PlayedSessions.RemoveRange(await data.PlayedSessions.Where(p => p.UserId == id).ToListAsync(cancellationToken));
        data.TableSeats.RemoveRange(await data.TableSeats.Where(s => s.UserId == id).ToListAsync(cancellationToken));
        await LeaveSchedule(id, cancellationToken);
        await publishEndpoint.Publish(new UserProfileDataChangedEvent(id, user.UserName, string.Empty, true), cancellationToken);
        await data.SaveChangesAsync(cancellationToken);

        if (Uri.TryCreate(picture, UriKind.Absolute, out var uri) && uri.AbsolutePath.TrimStart('/').StartsWith($"avatars/{id}-", StringComparison.Ordinal))
            await blobStorage.DeleteFileAsync(StorageFileKey.ExtractKeyFromUrl(picture), cancellationToken);
        await notifier.FriendsChanged(friends.Select(f => f.Id).ToArray());
        return Unit.Default;
    }

    private async Task LeaveSchedule(Guid id, CancellationToken ct)
    {
        data.BusyTimes.RemoveRange(await data.BusyTimes.Where(b => b.UserId == id).ToListAsync(ct));
        data.SessionAnswers.RemoveRange(await data.SessionAnswers.Where(a => a.UserId == id).ToListAsync(ct));
        data.PollVotes.RemoveRange(await data.PollVotes.Where(v => v.UserId == id).ToListAsync(ct));
        data.PartyMembers.RemoveRange(await data.PartyMembers.Where(m => m.UserId == id).ToListAsync(ct));
        // Nobody is left to run it: nobody is to be reminded of it.
        var left = await data.Parties.Where(p => p.Members.Any(m => m.UserId == id) && !p.Members.Any(m => m.UserId != id && m.Rights != ScheduleRights.None))
            .Select(p => p.CampaignId).ToListAsync(ct);
        foreach (var campaignId in left)
            await data.DropParty(campaignId, ct);
    }
}
