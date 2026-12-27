using Domain.Interfaces.Notifications;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Notifications.UnreadCount;

public class UnreadCountQueryHandler(INotificationRepository notifications)
    : IRequestHandler<UnreadCountQuery, Either<Error, UnreadCountQuery.Result>>
{
    public async Task<Either<Error, UnreadCountQuery.Result>> Handle(UnreadCountQuery request, CancellationToken cancellationToken)
    {
        var me = request.AuthorizeData.UserId;
        if (!string.IsNullOrEmpty(request.Locale)
            && (await notifications.GetSettingsAsync(me, cancellationToken)).Language != request.Locale)
            await notifications.ChangeSettingsAsync(me, s => s.Language = request.Locale, cancellationToken);

        return new UnreadCountQuery.Result(await notifications.Of(me).CountAsync(n => !n.IsRead, cancellationToken));
    }
}
