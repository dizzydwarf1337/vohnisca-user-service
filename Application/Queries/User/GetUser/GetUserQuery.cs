using Application.Core.Mediatr.Requests;
using Application.Core.Users;
using Domain.Models.Users.Enums;

namespace Application.Queries.User.GetUser;

public class GetUserQuery : UserRequest<GetUserQuery.User>
{
    public Guid Id { get; set; }

    // Closed: a private profile to someone who isn't a friend, only the name and the picture. RequestId: the request
    // between the two that waits for an answer. Ratings: of a closed one only those the viewer may vote for.
    public record User(
        Guid Id,
        string UserName,
        string Bio,
        string ProfilePicturePath,
        DateTime CreatedAt,
        bool IsFriends,
        bool IsClosed,
        UserRelation Relation,
        Guid? RequestId,
        bool CanRequest,
        bool StatsVisible,
        bool IsOnline,
        DateTime? LastSeen,
        UserRatings Ratings);
}
