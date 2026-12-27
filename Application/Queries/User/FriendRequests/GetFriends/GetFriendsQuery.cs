using Application.Core.Mediatr.Requests;
using Application.Core.Requests;
using Application.Core.Responses;

namespace Application.Queries.User.FriendRequests.GetFriends;

// The ones here first, then the rest, each by name.
public class GetFriendsQuery : UserRequest<PaginationResponse<GetFriendsQuery.Friend>>
{
    public PaginationSpecification Pagination { get; set; }
    public string? Search { get; set; }
    public bool OnlyOnline { get; set; }

    // LastSeen: null when the friend hides it. Table: the campaign played right now, null when hidden.
    public record Friend(Guid Id, string UserName, string ProfilePicturePath, DateTime? LastSeen, bool IsOnline, bool IsAtTable, string? Table);
}
