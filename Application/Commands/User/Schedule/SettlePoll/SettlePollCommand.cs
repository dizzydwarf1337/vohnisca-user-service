using Application.Core.Mediatr.Requests;
using FluentValidation;

namespace Application.Commands.User.Schedule.SettlePoll;

// One of the times is chosen: the session is planned, and the votes for it are its first answers.
public class SettlePollCommand : UserRequest<Guid>
{
    public Guid Id { get; set; }
    public Guid OptionId { get; set; }
    public string? Place { get; set; }
}

public class SettlePollCommandValidator : AbstractValidator<SettlePollCommand>
{
    public SettlePollCommandValidator() => RuleFor(x => x.Place).MaximumLength(300);
}
