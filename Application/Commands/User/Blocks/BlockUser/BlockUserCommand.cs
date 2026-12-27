using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Blocks.BlockUser;

public class BlockUserCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
}
