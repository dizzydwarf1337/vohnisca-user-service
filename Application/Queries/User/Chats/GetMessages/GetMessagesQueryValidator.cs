using FluentValidation;

namespace Application.Queries.User.Chats.GetMessages;

public class GetMessagesQueryValidator : AbstractValidator<GetMessagesQuery>
{
    public GetMessagesQueryValidator()
    {
        RuleFor(x => x.ChatId).NotEmpty();
        RuleFor(x => x.Take).InclusiveBetween(1, 100);
    }
}
