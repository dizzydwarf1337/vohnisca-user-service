using Application.Core.Mediatr.Requests;
using Application.Queries.User.Schedule.GetSchedule;
using Domain.Models.Schedule.Enums;
using FluentValidation;

namespace Application.Queries.User.Schedule.GetPartyAvailability;

// When the campaign's members can't play: the times they marked and the sessions they go to elsewhere. Why, nobody is told.
public class GetPartyAvailabilityQuery : UserRequest<GetPartyAvailabilityQuery.Member[]>
{
    public Guid CampaignId { get; set; }
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }

    public record Span(DateTime From, DateTime To);
    public record Member(Guid UserId, MemberRole Role, Span[] Busy);
}

public class GetPartyAvailabilityQueryValidator : AbstractValidator<GetPartyAvailabilityQuery>
{
    public GetPartyAvailabilityQueryValidator()
        => RuleFor(x => x.To).Must((x, to) => to > x.From && to - x.From <= TimeSpan.FromDays(GetScheduleQuery.DaysAtMost));
}
