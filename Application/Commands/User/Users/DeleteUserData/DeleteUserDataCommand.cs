using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Users.DeleteUserData;

// The account is deleted in the auth service. What others hold of the user (their side of a chat, a place in a campaign)
// stays, under a name that says nobody.
public class DeleteUserDataCommand : PublicRequest<Unit>
{
    public Guid UserId { get; set; }
}
