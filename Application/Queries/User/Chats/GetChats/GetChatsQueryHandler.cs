using Application.Interfaces.Data;
using LanguageExt;
using LanguageExt.Common;
using MediatR;

namespace Application.Queries.User.Chats.GetChats;

public class GetChatsQueryHandler(IUserData data) : IRequestHandler<GetChatsQuery, Either<Error, ChatView[]>>
{
    private const int Most = 200;

    public async Task<Either<Error, ChatView[]>> Handle(GetChatsQuery query, CancellationToken cancellationToken)
    {
        var userId = query.AuthorizeData.UserId;
        var chats = ChatView.Of(data, userId).Where(c => c.Messages.Any())
            .OrderByDescending(c => c.Messages.Max(m => m.SentAt)).Take(Most);
        return await ChatView.Read(data, chats, userId, cancellationToken);
    }
}
