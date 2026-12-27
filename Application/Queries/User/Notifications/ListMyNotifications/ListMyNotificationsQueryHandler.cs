using System.Text.Json;
using Application.Core.Responses;
using Domain.Interfaces.Notifications;
using Domain.Models.Notifications;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Notifications.ListMyNotifications;

public class ListMyNotificationsQueryHandler(INotificationRepository notifications)
    : IRequestHandler<ListMyNotificationsQuery, Either<Error, PaginationResponse<ListMyNotificationsQuery.Item>>>
{
    private const int PageSize = 20;

    // The old kind, with its text written down: the client shows its title and content as they are.
    private const string PlainText = "system.text";

    public async Task<Either<Error, PaginationResponse<ListMyNotificationsQuery.Item>>> Handle(ListMyNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var mine = notifications.Of(request.AuthorizeData.UserId).AsNoTracking();
        if (request.UnreadOnly) mine = mine.Where(n => !n.IsRead);

        var pages = (int)Math.Ceiling(await mine.CountAsync(cancellationToken) / (double)PageSize);
        var rows = await mine
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip((request.Page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        return new PaginationResponse<ListMyNotificationsQuery.Item>(
            request.Page, PageSize, request.Page < pages, pages, rows.Select(Item).ToArray());
    }

    private static ListMyNotificationsQuery.Item Item(Notification n) => new(
        n.Id,
        n.Code ?? PlainText,
        n.Code is null
            ? JsonSerializer.SerializeToElement(new { title = n.Title, content = n.Content })
            : JsonSerializer.Deserialize<JsonElement>(n.Args),
        n.Link, n.CampaignId, n.ActorId, n.Count, n.CreatedAt, n.ReadAt);
}
