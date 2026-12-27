using System.Text.Json;
using Application.Core.Mediatr.Requests;
using Application.Core.Requests;
using Application.Core.Responses;
using Domain.Models.Notifications.Enums;

namespace Application.Queries.User.Notifications.GetNotifications;

public class GetNotificationsQuery : UserRequest<PaginationResponse<GetNotificationsQuery.Item>>
{
    public PaginationSpecification Pagination { get; set; }

    public record Person(Guid Id, string UserName, string ProfilePicturePath);

    // Count: how many events of one kind it stands for; EventArgs, Actor and CreatedAt are the last one's.
    public record Item(Guid Id, NotificationKind Kind, string Title, string Content, bool IsRead, DateTime CreatedAt, Person? Actor,
        Guid? SubjectId = null, IReadOnlyDictionary<string, string>? Args = null,
        string? Code = null, JsonElement? EventArgs = null, string? Link = null, Guid? CampaignId = null, int Count = 1);
}
