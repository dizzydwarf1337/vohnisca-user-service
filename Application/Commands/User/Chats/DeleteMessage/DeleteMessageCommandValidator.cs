using FluentValidation;

namespace Application.Commands.User.Chats.DeleteMessage;

public class DeleteMessageCommandValidator : AbstractValidator<DeleteMessageCommand>
{
    public DeleteMessageCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}
