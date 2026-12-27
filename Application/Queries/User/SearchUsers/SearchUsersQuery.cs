using Application.Core.Mediatr.Requests;
using Domain.Models.Users.Enums;

namespace Application.Queries.User.SearchUsers;

public class SearchUsersQuery : UserRequest<SearchUsersQuery.Found[]>
{
    public string Search { get; set; }

    // CanRequest: a request to them would be taken (their policy, no request yet). RequestId: the one waiting for the
    // viewer's answer.
    public record Found(Guid Id, string UserName, string ProfilePicturePath, UserRelation Relation, bool CanRequest, Guid? RequestId);
}
