using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Application.Queries.User.Chats;
using Domain.Common;
using Domain.Models.Chats;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Chats.ReadChat;

public class ReadChatCommandHandler(IUserData data, IUserNotifier notifier) : IRequestHandler<ReadChatCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(ReadChatCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var two = await ChatView.Of(data, userId).Where(c => c.Id == command.ChatId)
            .SelectMany(c => c.Participants).Select(p => p.Id).ToListAsync(cancellationToken);
        if (two.Count == 0)
            return Refusal.ChatNotFound;

        var unread = await data.Messages
            .Where(m => m.ChatId == command.ChatId && m.SenderId != userId && m.ReadStatuses.All(r => r.UserId != userId))
            .Select(m => m.Id).ToListAsync(cancellationToken);
        if (unread.Count == 0)
            return Unit.Default;

        foreach (var id in unread)
            MessageReadStatus.Create(id, userId).IfRight(s => data.MessageReadStatuses.Add(s));
        try
        {
            await data.SaveChangesAsync(cancellationToken);
        }
        // Read in another tab at the same moment.
        catch (DbUpdateException) when (data.MessageReadStatuses.Any(r => r.UserId == userId && unread.Contains(r.MessageId))) { }

        foreach (var id in two) await notifier.ChatRead(id, command.ChatId, userId);
        return Unit.Default;
    }
}
