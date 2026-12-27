using FluentValidation;

namespace Application.Commands.User.Blocks.BlockUser;

public class BlockUserCommandValidator : AbstractValidator<BlockUserCommand>
{
    public BlockUserCommandValidator() => RuleFor(x => x.Id).NotEmpty().WithName("User id");
}
