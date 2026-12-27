using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Users.ChangeUserEmail;

// The auth service's word: the new address is confirmed there.
public class ChangeUserEmailCommand : PublicRequest<Unit>
{
    public Guid UserId { get; set; }
    public string UserMail { get; set; }
}
