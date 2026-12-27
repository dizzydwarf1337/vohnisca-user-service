using FluentValidation;

namespace Application.Commands.User.Blocks.UnblockUser;

public class UnblockUserCommandValidator : AbstractValidator<UnblockUserCommand>
{
    public UnblockUserCommandValidator() => RuleFor(x => x.Id).NotEmpty().WithName("User id");
}
