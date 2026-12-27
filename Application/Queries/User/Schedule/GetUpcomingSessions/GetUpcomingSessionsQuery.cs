using Application.Core.Mediatr.Requests;
using Application.Core.Schedule;
using FluentValidation;

namespace Application.Queries.User.Schedule.GetUpcomingSessions;

// The next ones not over yet, of one campaign or of all.
public class GetUpcomingSessionsQuery : UserRequest<SessionView[]>
{
    public Guid? CampaignId { get; set; }
    public int Take { get; set; } = 3;
}

public class GetUpcomingSessionsQueryValidator : AbstractValidator<GetUpcomingSessionsQuery>
{
    public GetUpcomingSessionsQueryValidator() => RuleFor(x => x.Take).InclusiveBetween(1, 20);
}
