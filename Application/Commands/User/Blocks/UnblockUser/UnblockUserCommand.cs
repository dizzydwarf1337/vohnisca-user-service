using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Blocks.UnblockUser;

public class UnblockUserCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
}
