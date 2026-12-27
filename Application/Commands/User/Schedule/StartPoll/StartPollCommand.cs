using Application.Core.Mediatr.Requests;
using FluentValidation;

namespace Application.Commands.User.Schedule.StartPoll;

// Anyone in the campaign, a player too, offers when to play. Whoever offers is for every one of the times.
public class StartPollCommand : UserRequest<Guid>
{
    public Guid CampaignId { get; set; }
    public string? Title { get; set; }
    public string? Notes { get; set; }
    public int Minutes { get; set; }
    public string TimeZone { get; set; }
    public DateTimeOffset? ClosesAt { get; set; }
    public DateTimeOffset[] Times { get; set; }
}

public class StartPollCommandValidator : AbstractValidator<StartPollCommand>
{
    public StartPollCommandValidator()
    {
        RuleFor(x => x.CampaignId).NotEmpty();
        RuleFor(x => x.Title).MaximumLength(120);
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.Minutes).InclusiveBetween(15, 24 * 60);
        RuleFor(x => x.TimeZone).MustBeTimeZone();
        RuleFor(x => x.Times).NotEmpty().Must(t => t is null || t.Length <= 12);
    }
}
