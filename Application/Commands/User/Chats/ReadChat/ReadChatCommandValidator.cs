using FluentValidation;

namespace Application.Commands.User.Chats.ReadChat;

public class ReadChatCommandValidator : AbstractValidator<ReadChatCommand>
{
    public ReadChatCommandValidator() => RuleFor(x => x.ChatId).NotEmpty();
}
