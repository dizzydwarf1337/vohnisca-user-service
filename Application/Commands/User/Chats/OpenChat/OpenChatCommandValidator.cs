using FluentValidation;

namespace Application.Commands.User.Chats.OpenChat;

public class OpenChatCommandValidator : AbstractValidator<OpenChatCommand>
{
    public OpenChatCommandValidator() => RuleFor(x => x.UserId).NotEmpty().WithName("User id");
}
