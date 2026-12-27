using Application.Core.Mediatr.Requests;
using Domain.Models.Schedule.Enums;
using FluentValidation;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.VotePoll;

// All the user's votes: a time left out has none.
public class VotePollCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
    public Vote[] Votes { get; set; }

    public record Vote(Guid OptionId, VoteKind Kind);
}

public class VotePollCommandValidator : AbstractValidator<VotePollCommand>
{
    public VotePollCommandValidator()
    {
        RuleFor(x => x.Votes).NotNull();
        RuleForEach(x => x.Votes).ChildRules(v => v.RuleFor(x => x.Kind).IsInEnum());
    }
}
