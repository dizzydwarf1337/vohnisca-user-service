using Application.Core.Mediatr.Requests;

namespace Application.Queries.User.GetPeople;

// The names and the pictures of several people at once: what every profile shows, a closed one too. Who is deleted isn't there.
public class GetPeopleQuery : UserRequest<GetPeopleQuery.Person[]>
{
    public Guid[] Ids { get; set; }

    public record Person(Guid Id, string UserName, string ProfilePicturePath);
}
