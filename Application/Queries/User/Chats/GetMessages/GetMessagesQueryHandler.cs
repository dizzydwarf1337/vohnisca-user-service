using Application.Interfaces.Data;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Chats.GetMessages;

public class GetMessagesQueryHandler(IUserData data) : IRequestHandler<GetMessagesQuery, Either<Error, GetMessagesQuery.Page>>
{
    public async Task<Either<Error, GetMessagesQuery.Page>> Handle(GetMessagesQuery query, CancellationToken cancellationToken)
    {
        if (!await ChatView.Of(data, query.AuthorizeData.UserId).AnyAsync(c => c.Id == query.ChatId, cancellationToken))
            return Refusal.ChatNotFound;

        var messages = data.Messages.AsNoTracking().Where(m => m.ChatId == query.ChatId);
        if (query.Before is { } before)
        {
            var from = await messages.Where(m => m.Id == before).Select(m => (DateTime?)m.SentAt).FirstOrDefaultAsync(cancellationToken);
            if (from is null)
                return Refusal.MessageNotFound;
            messages = messages.Where(m => m.SentAt < from || m.SentAt == from && m.Id.CompareTo(before) < 0);
        }

        var latest = await messages.OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id).Take(query.Take + 1)
            .Select(m => new ChatMessage(m.Id, m.ChatId, m.SenderId, m.Content, m.SentAt, m.IsDeleted, m.ReadStatuses.Any(r => r.UserId != m.SenderId)))
            .ToListAsync(cancellationToken);
        return new GetMessagesQuery.Page(latest.Take(query.Take).Reverse().ToArray(), latest.Count > query.Take);
    }
}
