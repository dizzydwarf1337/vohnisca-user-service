using Application.Core.Mediatr.Requests;
using Application.Core.Schedule;
using FluentValidation;

namespace Application.Queries.User.Schedule.GetSchedule;

// All that the calendar shows between two moments, of every campaign of the user's.
public class GetScheduleQuery : UserRequest<GetScheduleQuery.Result>
{
    public const int DaysAtMost = 100;

    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }

    public record Campaign(Guid Id, string Title, bool CanPlan, PersonView[] People);
    public record Busy(Guid Id, DateTime From, DateTime To, string? Note);

    // Polls: the open ones, whatever their times.
    public record Result(Campaign[] Campaigns, SessionView[] Sessions, PollView[] Polls, Busy[] Busy);
}

public class GetScheduleQueryValidator : AbstractValidator<GetScheduleQuery>
{
    public GetScheduleQueryValidator() => RuleFor(x => x.To).Must((x, to) => to > x.From && to - x.From <= TimeSpan.FromDays(GetScheduleQuery.DaysAtMost));
}
