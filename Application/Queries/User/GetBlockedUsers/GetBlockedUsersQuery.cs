using Application.Core.Mediatr.Requests;

namespace Application.Queries.User.GetBlockedUsers;

public class GetBlockedUsersQuery : UserRequest<GetBlockedUsersQuery.Blocked[]>
{
    public record Blocked(Guid Id, string UserName, string ProfilePicturePath, DateTime BlockedAt);
}
