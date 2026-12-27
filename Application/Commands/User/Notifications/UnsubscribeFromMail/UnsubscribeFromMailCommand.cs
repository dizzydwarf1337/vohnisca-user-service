using Application.Core.Mediatr.Requests;
using LanguageExt;

namespace Application.Commands.User.Notifications.UnsubscribeFromMail;

// Out of a letter, by someone who isn't signed in.
public class UnsubscribeFromMailCommand : PublicRequest<Unit>
{
    public string Key { get; set; }
}
