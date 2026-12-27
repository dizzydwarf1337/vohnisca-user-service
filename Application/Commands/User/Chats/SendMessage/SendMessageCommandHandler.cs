using Application.Core.Users;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Application.Queries.User.Chats;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Commands.User.Chats.SendMessage;

public class SendMessageCommandHandler(IUserData data, IUserNotifier notifier) : IRequestHandler<SendMessageCommand, Either<Error, ChatMessage>>
{
    public async Task<Either<Error, ChatMessage>> Handle(SendMessageCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        if (await Said(command.Id, cancellationToken) is { } said)
            return said.ChatId == command.ChatId && said.SenderId == userId ? said : Refusal.MessageNotFound;

        var other = await ChatView.Of(data, userId).Where(c => c.Id == command.ChatId)
            .Select(c => (Guid?)c.Participants.First(p => p.Id != userId).Id).FirstOrDefaultAsync(cancellationToken);
        if (other is not { } to)
            return Refusal.ChatNotFound;
        if (!await data.AreFriends(userId, to, cancellationToken))
            return Refusal.MessagesToFriendsOnly;

        return await Domain.Models.Chats.Message.Create(command.ChatId, userId, command.Content.Trim(), id: command.Id)
            .BindAsync(m => Send(m, to, cancellationToken));
    }

    private async Task<Either<Error, ChatMessage>> Send(Domain.Models.Chats.Message message, Guid to, CancellationToken ct)
    {
        data.Messages.Add(message);
        try
        {
            await data.SaveChangesAsync(ct);
        }
        // Sent twice at once: the first one said it.
        catch (DbUpdateException) when (data.Messages.Any(m => m.Id == message.Id && m.SenderId == message.SenderId)) { }

        var view = new ChatMessage(message.Id, message.ChatId, message.SenderId, message.Content, message.SentAt, false, false);
        await notifier.MessageReceived(to, view);
        await notifier.MessageReceived(message.SenderId, view);
        return view;
    }

    private Task<ChatMessage?> Said(Guid id, CancellationToken ct)
        => data.Messages.AsNoTracking().Where(m => m.Id == id)
            .Select(m => new ChatMessage(m.Id, m.ChatId, m.SenderId, m.Content, m.SentAt, m.IsDeleted, m.ReadStatuses.Any(r => r.UserId != m.SenderId)))
            .FirstOrDefaultAsync(ct);
}
