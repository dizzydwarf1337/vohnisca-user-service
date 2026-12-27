using Application.Core.Responses;
using Application.Core.Users;
using Application.Interfaces.Data;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Notifications.GetNotifications;

public class GetNotificationsQueryHandler(IUserData data)
    : IRequestHandler<GetNotificationsQuery, Either<Error, PaginationResponse<GetNotificationsQuery.Item>>>
{
    public async Task<Either<Error, PaginationResponse<GetNotificationsQuery.Item>>> Handle(GetNotificationsQuery query, CancellationToken cancellationToken)
    {
        var page = await data.Notifications.AsNoTracking()
            .Where(n => n.UserId == query.AuthorizeData.UserId && n.OnSite)
            .OrderByDescending(n => n.CreatedAt).ThenBy(n => n.Id)
            .Include(n => n.Actor)
            .ToPageAsync(query.Pagination, cancellationToken);
        return page.Map(n => n.ToItem(n.Actor));
    }
}
