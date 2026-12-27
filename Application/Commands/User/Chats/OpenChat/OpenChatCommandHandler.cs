using Application.Core.Users;
using Application.Interfaces.Data;
using Application.Queries.User.Chats;
using Domain.Common;
using Domain.Models.Chats;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Commands.User.Chats.OpenChat;

public class OpenChatCommandHandler(IUserData data) : IRequestHandler<OpenChatCommand, Either<Error, ChatView>>
{
    public async Task<Either<Error, ChatView>> Handle(OpenChatCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var pair = Chat.PairOf(userId, command.UserId);
        if (await Find(pair, userId, cancellationToken) is { } chat)
            return chat;

        // What was said stays readable after a friendship; a new chat is for friends.
        if (!await data.AreFriends(userId, command.UserId, cancellationToken))
            return Refusal.MessagesToFriendsOnly;

        var two = await data.Users.Where(u => u.Id == userId || u.Id == command.UserId).ToListAsync(cancellationToken);
        return await Chat.CreatePrivateChat(two.Single(u => u.Id == command.UserId), two.Single(u => u.Id == userId))
            .BindAsync(c => Save(c, pair, userId, cancellationToken));
    }

    private async Task<Either<Error, ChatView>> Save(Chat chat, string pair, Guid userId, CancellationToken ct)
    {
        data.Chats.Add(chat);
        try
        {
            await data.SaveChangesAsync(ct);
        }
        // The other one opened it at the same moment.
        catch (DbUpdateException) when (data.Chats.Any(c => c.PairKey == pair)) { }

        return await Find(pair, userId, ct) is { } view ? view : Refusal.ChatNotFound;
    }

    private async Task<ChatView?> Find(string pair, Guid userId, CancellationToken ct)
        => (await ChatView.Read(data, ChatView.Of(data, userId).Where(c => c.PairKey == pair), userId, ct)).FirstOrDefault();
}
