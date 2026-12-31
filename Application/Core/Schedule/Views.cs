using Application.Interfaces.Data;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Domain.Models.Users;

namespace Application.Core.Schedule;

public record PersonView(Guid Id, string UserName, string ProfilePicturePath, MemberRole Role, bool Plays);

public record AnswerView(PersonView Person, AnswerKind? Answer, string? Comment, DateTime? AnsweredAt);

public record SeriesView(Guid Id, RepeatKind Repeat, int Every, DayOfWeek[] Days, DateOnly? Until, int? Count, bool Stopped);

// A planned session as one of its campaign's members sees it. Answers has everyone, the silent ones too.
public record SessionView(
    Guid Id, Guid CampaignId, string Campaign, string Title, string Notes, string Place,
    DateTime StartsAt, int Minutes, string TimeZone, int? MinPlayers, int? AnswerHours, DateTime? AnswerBy,
    SessionState State, string? CancelReason, SeriesView? Series, Guid PlannedBy, bool CanPlan, bool CanCancel, bool CanRemind,
    AnswerKind? MyAnswer, string? MyComment, AnswerView[] Answers, DateTime? NudgedAt, Guid? PlanId);

public record VoteView(Guid UserId, VoteKind Vote);

public record OptionView(Guid Id, DateTime StartsAt, VoteView[] Votes);

public record PollView(
    Guid Id, Guid CampaignId, string Campaign, string Title, string Notes, int Minutes, string TimeZone,
    DateTime CreatedAt, DateTime? ClosesAt, bool TakesVotes, PollState State, Guid? SessionId, Guid StartedBy, bool CanSettle, bool CanDrop,
    PersonView[] People, OptionView[] Options);

public static class Views
{
    public static async Task<SessionView[]> ViewsOf(this IUserData data, IReadOnlyCollection<PlannedSession> sessions, Guid userId, CancellationToken ct)
    {
        var people = await data.PeopleOf(sessions.SelectMany(s => s.Party.Members).Select(m => m.UserId), ct);
        return sessions.Select(s =>
        {
            var mine = s.Answers.FirstOrDefault(a => a.UserId == userId);
            return new SessionView(s.Id, s.CampaignId, s.Party.Title, s.Terms.Title, s.Terms.Notes, s.Terms.Place,
                s.StartsAt, s.Terms.Minutes, s.TimeZone, s.Terms.MinPlayers, s.Terms.AnswerHours, s.AnswerBy,
                s.State, s.CancelReason,
                s.Series is { } r ? new SeriesView(r.Id, r.Repeat, r.Every, r.Weekdays.ToArray(), r.Until, r.Count, r.Stopped) : null,
                s.PlannedBy, s.Party.May(userId, ScheduleRights.Plan), s.Party.May(userId, ScheduleRights.Cancel), s.Party.May(userId, ScheduleRights.Remind),
                mine?.Kind, mine?.Comment,
                People(s.Party, people).Select(p => s.Answers.FirstOrDefault(a => a.UserId == p.Id) is { } said
                    ? new AnswerView(p, said.Kind, said.Comment, said.AnsweredAt)
                    : new AnswerView(p, null, null, null)).ToArray(),
                s.NudgedAt,
                // The plan is the game masters' secret; a co-master sees it without schedule.plan too.
                s.Party.Member(userId)?.Role is MemberRole.Master or MemberRole.CoMaster ? s.PlanId : null);
        }).ToArray();
    }

    public static async Task<PollView[]> ViewsOf(this IUserData data, IReadOnlyCollection<SessionPoll> polls, Guid userId, DateTime now, CancellationToken ct)
    {
        var people = await data.PeopleOf(polls.SelectMany(p => p.Party.Members).Select(m => m.UserId), ct);
        return polls.Select(p => new PollView(p.Id, p.CampaignId, p.Party.Title, p.Title, p.Notes, p.Minutes, p.TimeZone,
            p.CreatedAt, p.ClosesAt, p.TakesVotes(now), p.State, p.SessionId, p.StartedBy,
            p.Party.May(userId, ScheduleRights.Polls), p.Party.May(userId, ScheduleRights.Polls) || p.StartedBy == userId,
            People(p.Party, people).ToArray(),
            p.Options.OrderBy(o => o.StartsAt).Select(o => new OptionView(o.Id, o.StartsAt,
                o.Votes.Where(v => p.Party.Member(v.UserId) is not null).Select(v => new VoteView(v.UserId, v.Kind)).ToArray())).ToArray())).ToArray();
    }

    // The game master first, then by name.
    public static IEnumerable<PersonView> People(Party party, IReadOnlyDictionary<Guid, User> known)
        => party.Members.Where(m => known.ContainsKey(m.UserId)).OrderByDescending(m => m.Role).ThenBy(m => known[m.UserId].UserName, StringComparer.OrdinalIgnoreCase)
            .Select(m => new PersonView(m.UserId, known[m.UserId].UserName, known[m.UserId].ProfilePicturePath, m.Role, m.Plays));
}
