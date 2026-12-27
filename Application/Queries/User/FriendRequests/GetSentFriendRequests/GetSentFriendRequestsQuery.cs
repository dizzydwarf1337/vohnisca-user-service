using Application.Core.Mediatr.Requests;
using Application.Core.Requests;
using Application.Core.Responses;
using Domain.Models.Users.Enums;

namespace Application.Queries.User.FriendRequests.GetSentFriendRequests;

public class GetSentFriendRequestsQuery : UserRequest<PaginationResponse<GetSentFriendRequestsQuery.FriendRequest>>
{
    public PaginationSpecification Pagination { get; set; }

    // Without the ones decided already.
    public bool OnlyPending { get; set; }

    // UserId, UserName and ProfilePicturePath are of the other one.
    public record FriendRequest(
        Guid Id,
        Guid UserId,
        string UserName,
        string ProfilePicturePath,
        FriendRequestStatus Status,
        DateTime SentAt,
        DateTime? StatusChangedAt);
}
