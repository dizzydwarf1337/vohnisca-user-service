using FluentValidation;

namespace Application.Commands.User.Users.RateUser;

public class RateUserCommandValidator : AbstractValidator<RateUserCommand>
{
    public RateUserCommandValidator() => RuleFor(x => x.Role).NotNull().IsInEnum();
}
