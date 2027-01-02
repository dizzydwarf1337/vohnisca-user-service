using Application.Commands.Play.RecordPlayedSession;
using Application.Commands.Schedule.ApplyMembership;
using Application.Commands.User.Schedule.AddBusyTime;
using Application.Commands.User.Schedule.AnswerSession;
using Application.Commands.User.Schedule.CancelSession;
using Application.Commands.User.Schedule.ChangeSession;
using Application.Commands.User.Schedule.DeleteBusyTime;
using Application.Commands.User.Schedule.DropPoll;
using Application.Commands.User.Schedule.LinkGameSession;
using Application.Commands.User.Schedule.NudgeSession;
using Application.Commands.User.Schedule.PlanSession;
using Application.Commands.User.Schedule.RenewCalendarKey;
using Application.Commands.User.Schedule.RestoreSession;
using Application.Commands.User.Schedule.SetSessionPlan;
using Application.Commands.User.Schedule.SettlePoll;
using Application.Commands.User.Schedule.StartPoll;
using Application.Commands.User.Schedule.VotePoll;
using Application.Commands.User.Settings.UpdateSettings;
using Application.Commands.User.Users.DeleteUserData;
using Application.Core.Schedule;
using Application.Events;
using Application.Interfaces.Campaigns;
using Application.Queries.Public.GetCalendar;
using Application.Queries.User.Notifications.GetNotifications;
using Application.Queries.User.Schedule.GetCalendarKey;
using Application.Queries.User.Schedule.GetPartyAvailability;
using Application.Queries.User.Schedule.GetPlannedSession;
using Application.Queries.User.Schedule.GetSchedule;
using Application.Queries.User.Schedule.GetSessionPoll;
using Application.Queries.User.Schedule.GetUpcomingSessions;
using Application.Queries.User.Settings.GetSettings;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Domain.Models.Schedule.Enums;
using Microsoft.EntityFrameworkCore;
using Tests.Integration.Infra;

namespace Tests.Integration;

public class ScheduleTests : IAsyncLifetime
{
    private readonly World _world = new();
    private Guid _gm, _lira, _borin, _campaign;

    public async Task InitializeAsync()
    {
        await _world.InitializeAsync();
        (_gm, _lira, _borin) = (await _world.User("Mira"), await _world.User("Lira"), await _world.User("Borin"));
        _campaign = Campaign("Корона", (_gm, "master"), (_lira, "player"), (_borin, "player"));
    }

    public Task DisposeAsync() => _world.DisposeAsync();

    private Guid Campaign(string title, params (Guid User, string Role)[] members)
    {
        var id = Guid.NewGuid();
        _world.Campaigns[id] = (title, members.Select(m => new ICampaigns.Member(m.User, m.Role)).ToList(), 1);
        return id;
    }

    private DateTime Now => _world.Time.Now;
    private void Pass(TimeSpan time) => _world.Time.Now += time;

    // Friday at 18:00 UTC, four days ahead of the world's Monday noon.
    private DateTime Friday => new(2027, 1, 8, 18, 0, 0, DateTimeKind.Utc);

    private PlanSessionCommand Plan(DateTime? at = null, PlanSessionCommand.RepeatRule? repeat = null, Guid? campaign = null, int? min = null, int? answerHours = null, Guid? plan = null)
        => new() { CampaignId = campaign ?? _campaign, Title = "Паром", Place = "https://call.example/1", StartsAt = at ?? Friday, TimeZone = "Europe/Warsaw", Minutes = 240, Repeat = repeat, MinPlayers = min, AnswerHours = answerHours, PlanId = plan };

    private static ChangeSessionCommand Change(SessionView s, DateTime? at = null, string? place = null, bool following = false)
        => new() { Id = s.Id, Title = s.Title, Notes = s.Notes, Place = place ?? s.Place, StartsAt = at ?? s.StartsAt, TimeZone = s.TimeZone, Minutes = s.Minutes, MinPlayers = s.MinPlayers, AnswerHours = s.AnswerHours, Following = following };

    private Task<SessionView> Session(Guid id, Guid? user = null) => _world.Ok(user ?? _gm, new GetPlannedSessionQuery { Id = id });
    private Task<GetScheduleQuery.Result> Schedule(Guid user, int days = 90) => _world.Ok(user, new GetScheduleQuery { From = Now, To = Now.AddDays(days) });
    private Task Answer(Guid user, Guid session, AnswerKind? answer, string? comment = null, bool following = false)
        => _world.Ok(user, new AnswerSessionCommand { Id = session, Answer = answer, Comment = comment, Following = following });

    private List<ScheduleLetterEvent> Letters(string kind) => _world.Published.OfType<ScheduleLetterEvent>().Where(l => l.Kind == kind).ToList();
    private async Task<List<GetNotificationsQuery.Item>> Notices(Guid user, NotificationKind kind)
        => (await _world.Ok(user, new GetNotificationsQuery { Pagination = new() { PageSize = 100 } })).Items.Where(n => n.Kind == kind).ToList();
    private static string Mail(Guid user) => $"{user:N}@example.com";

    [Fact]
    public async Task TheGameMasterPlans_AndEveryoneIsTold_EachInTheirOwnWords()
    {
        await _world.Ok(_lira, new UpdateSettingsCommand { Locale = "ru", TimeZone = "Asia/Tbilisi" });
        await _world.Ok(_borin, new UpdateSettingsCommand { MailSessions = false });
        var id = await _world.Ok(_gm, Plan());

        var notice = Assert.Single(await Notices(_lira, NotificationKind.SessionPlanned));
        Assert.Equal((id, "Корона", "Паром", "2027-01-08T18:00:00Z"), (notice.SubjectId!.Value, notice.Args!["campaign"], notice.Args["title"], notice.Args["startsAt"]));
        Assert.Equal("Mira", notice.Actor!.UserName);
        Assert.Empty(await Notices(_gm, NotificationKind.SessionPlanned));
        Assert.Contains((_lira, "schedule"), _world.Told);

        var letter = Assert.Single(Letters("sessionPlanned"));
        Assert.Equal((Mail(_lira), "ru", "Asia/Tbilisi", "Корона", Friday, "Mira"), (letter.UserMail, letter.Locale, letter.TimeZone, letter.Campaign, letter.StartsAt!.Value, letter.By));
        Assert.Contains($"UID:{id}@vohnisca", letter.Calendar);

        var seen = Assert.Single((await Schedule(_lira)).Sessions);
        Assert.False(seen.CanPlan);
        Assert.Null(seen.MyAnswer);
        Assert.Equal([("Mira", AnswerKind.Going), ("Borin", null), ("Lira", null)], seen.Answers.Select(a => (a.Person.UserName, a.Answer)));
    }

    [Fact]
    public async Task OnlyWhoRunsTheGamePlans_AndAStrangerSeesNothing()
    {
        var stranger = await _world.User("Zefir");
        Assert.Equal("permission.denied", await _world.No(_lira, Plan()));
        Assert.Equal("campaign.not-found", await _world.No(stranger, Plan()));
        Assert.Equal("schedule.in-past", await _world.No(_gm, Plan(Now.AddMinutes(-1))));
        Assert.Equal("validation.failed", await _world.No(_gm, new PlanSessionCommand { CampaignId = _campaign, StartsAt = Friday, TimeZone = "Mars/Olympus", Minutes = 60 }));

        var id = await _world.Ok(_gm, Plan());
        Assert.Equal("schedule.session-not-found", await _world.No(stranger, new GetPlannedSessionQuery { Id = id }));
        Assert.Equal("schedule.session-not-found", await _world.No(stranger, new AnswerSessionCommand { Id = id, Answer = AnswerKind.Going }));
        foreach (var refused in new[] { await _world.No(_lira, new CancelSessionCommand { Id = id }), await _world.No(_lira, Change(await Session(id))), await _world.No(_lira, new NudgeSessionCommand { Id = id }) })
            Assert.Equal("permission.denied", refused);
        Assert.Empty((await Schedule(stranger)).Sessions);
    }

    [Fact]
    public async Task ACoMaster_DoesWithTheScheduleWhatTheyWereGiven()
    {
        var (plans, cancels, polls, reminds, leads) = (await Co("Zefir", "schedule.plan"), await Co("Taisa", "schedule.cancel"),
            await Co("Grom", "schedule.polls"), await Co("Lunara", "schedule.remind"), await Co("Eldwin", "session.lead"));

        var id = await _world.Ok(plans, Plan());
        await Only(plans, Change(await Session(id), place: "Стол"));
        await Only(reminds, new NudgeSessionCommand { Id = id });
        await Only(cancels, new CancelSessionCommand { Id = id });
        await Only(cancels, new RestoreSessionCommand { Id = id });
        var poll = await _world.Ok(_lira, new StartPollCommand { CampaignId = _campaign, Minutes = 60, TimeZone = "UTC", Times = [Friday, Friday.AddDays(1)] });
        await Only(polls, new SettlePollCommand { Id = poll, OptionId = (await _world.Ok(_lira, new GetSessionPollQuery { Id = poll })).Options[0].Id });

        var seen = await Session(id, cancels);
        Assert.Equal((false, true, false), (seen.CanPlan, seen.CanCancel, seen.CanRemind));
        Assert.False(Assert.Single((await Schedule(cancels)).Campaigns).CanPlan);

        async Task<Guid> Co(string name, string right)
        {
            var user = await _world.User(name);
            _world.Campaigns[_campaign].Members.Add(new(user, "co_master", Permissions: [right]));
            return user;
        }

        // Everyone but the one given the right is refused.
        async Task Only<T>(Guid who, IRequest<Either<Error, T>> command)
        {
            foreach (var other in new[] { plans, cancels, polls, reminds, leads }.Where(u => u != who))
                Assert.Equal("permission.denied", await _world.No(other, command));
            await _world.Ok(who, command);
        }
    }

    [Fact]
    public async Task Answers_ReachThePlanner_TheLastWordOnly()
    {
        var id = await _world.Ok(_gm, Plan());
        await Answer(_lira, id, AnswerKind.Going);
        await Answer(_lira, id, AnswerKind.NotGoing, "  болею ");
        // The same answer with other words is no news.
        await Answer(_lira, id, AnswerKind.NotGoing, "болею сильно");

        var notice = Assert.Single(await Notices(_gm, NotificationKind.SessionAnswered));
        Assert.Equal(("notGoing", "болею", "Lira"), (notice.Args!["answer"], notice.Args["reason"], notice.Actor!.UserName));
        var mine = await Session(id, _lira);
        Assert.Equal((AnswerKind.NotGoing, "болею сильно"), (mine.MyAnswer!.Value, mine.MyComment));

        await Answer(_lira, id, null);
        Assert.Null((await Session(id, _lira)).MyAnswer);

        await _world.Ok(_gm, new CancelSessionCommand { Id = id });
        Assert.Equal("schedule.session-cancelled", await _world.No(_lira, new AnswerSessionCommand { Id = id, Answer = AnswerKind.Going }));
    }

    [Fact]
    public async Task Moved_AsksEveryoneAgain_ButANewPlaceDoesNot()
    {
        var id = await _world.Ok(_gm, Plan());
        await Answer(_lira, id, AnswerKind.Going);
        await _world.Ok(_gm, Change(await Session(id), place: "Дома у Миры"));
        Assert.Equal(AnswerKind.Going, (await Session(id, _lira)).MyAnswer);
        Assert.Single(await Notices(_lira, NotificationKind.SessionChanged));

        await _world.Ok(_gm, Change(await Session(id), Friday.AddDays(1)));
        var after = await Session(id, _lira);
        Assert.Equal((Friday.AddDays(1), null, "Дома у Миры"), (after.StartsAt, after.MyAnswer, after.Place));
        Assert.Equal(AnswerKind.Going, (await Session(id)).MyAnswer);
        var letter = Letters("sessionMoved").First(l => l.UserMail == Mail(_lira));
        Assert.Equal((Friday, Friday.AddDays(1)), (letter.WasAt!.Value, letter.StartsAt!.Value));

        // Reminded of by the new time.
        _world.Time.Now = Friday.AddHours(-1);
        await _world.RunJobs();
        Assert.Empty(await Reminders(1));
        _world.Time.Now = Friday.AddDays(1).AddHours(-1);
        await _world.RunJobs();
        Assert.NotEmpty(await Reminders(1));

        async Task<List<ScheduleLetterEvent>> Reminders(int hours)
        {
            await Task.CompletedTask;
            return Letters("sessionReminder").Where(l => l.StartsAt == Now.AddHours(hours)).ToList();
        }
    }

    [Fact]
    public async Task ASeries_IsAnsweredMovedAndCancelled_OneByOne_OrFromOneOn()
    {
        await _world.Ok(_gm, Plan(repeat: new(RepeatKind.Weekly, Count: 5)));
        // One letter for all of them.
        var letter = Assert.Single(Letters("sessionPlanned"), l => l.UserMail == Mail(_lira));
        Assert.Equal((true, 5), (letter.Repeats, letter.Dates.Count));
        async Task<SessionView[]> All() => (await Schedule(_lira)).Sessions;
        var sessions = await All();
        Assert.Equal(5, sessions.Length);
        Assert.All(sessions, s => Assert.Equal(AnswerKind.Going, s.Answers.Single(a => a.Person.Id == _gm).Answer));

        await Answer(_lira, sessions[1].Id, AnswerKind.Going, following: true);
        await Answer(_lira, sessions[2].Id, AnswerKind.NotGoing);
        Assert.Equal([null, AnswerKind.Going, AnswerKind.NotGoing, AnswerKind.Going, AnswerKind.Going], (await All()).Select(s => s.MyAnswer));

        await _world.Ok(_gm, new CancelSessionCommand { Id = sessions[1].Id, Reason = "Отпуск" });
        await _world.Ok(_gm, Change(await Session(sessions[3].Id), sessions[3].StartsAt.AddDays(1).AddHours(-2), following: true));
        var after = await All();
        Assert.Equal([SessionState.Planned, SessionState.Cancelled, SessionState.Planned, SessionState.Planned, SessionState.Planned], after.Select(s => s.State));
        Assert.Equal("Отпуск", after[1].CancelReason);
        Assert.Equal([Friday, Friday.AddDays(7), Friday.AddDays(14), Friday.AddDays(22).AddHours(-2), Friday.AddDays(29).AddHours(-2)], after.Select(s => s.StartsAt));

        await _world.Ok(_gm, new CancelSessionCommand { Id = sessions[2].Id, Following = true });
        Assert.Equal([SessionState.Planned, SessionState.Cancelled, SessionState.Cancelled, SessionState.Cancelled, SessionState.Cancelled], (await All()).Select(s => s.State));
        Assert.True((await All())[0].Series!.Stopped);

        await _world.Ok(_gm, new RestoreSessionCommand { Id = sessions[1].Id });
        Assert.Equal((SessionState.Planned, null), ((await All())[1].State, (await All())[1].CancelReason));
        // Only the two that take place have jobs.
        Assert.Equal(2, await _world.Data(d => d.Jobs.Where(j => j.Kind == JobKind.Tally).CountAsync()));
    }

    [Fact]
    public async Task AnEndlessSeries_GoesOnByItself()
    {
        await _world.Ok(_gm, Plan(repeat: new(RepeatKind.Weekly)));
        var last = await _world.Data(d => d.PlannedSessions.MaxAsync(s => s.StartsAt));
        for (var week = 0; week < 3; week++)
        {
            Pass(TimeSpan.FromDays(7));
            await _world.RunJobs();
        }
        Assert.Equal(last.Date.AddDays(21), (await _world.Data(d => d.PlannedSessions.MaxAsync(s => s.StartsAt))).Date);
        Assert.Equal(1, await _world.Data(d => d.PlannedSessions.GroupBy(s => s.StartsAt).Select(g => g.Count()).MaxAsync()));
        Assert.Single(Letters("sessionPlanned"), l => l.UserMail == Mail(_lira));
    }

    [Fact]
    public async Task Reminders_ComeWhenEachAskedFor_OnceEach_AndNotToWhoRefused()
    {
        await _world.Ok(_borin, new UpdateSettingsCommand { ReminderLeads = [180] });
        var id = await _world.Ok(_gm, Plan());
        await Answer(_lira, id, AnswerKind.Going);

        _world.Time.Now = Friday.AddDays(-1);
        await Task.WhenAll(_world.RunJobs(), _world.RunJobs(), _world.RunJobs());
        Assert.Equal(new[] { Mail(_gm), Mail(_lira) }.Order(), Letters("sessionReminder").Select(l => l.UserMail).Order());
        Assert.Equal("going", Letters("sessionReminder").Single(l => l.UserMail == Mail(_lira)).Answer);

        await Answer(_lira, id, AnswerKind.NotGoing);
        _world.Time.Now = Friday.AddHours(-3);
        await _world.RunJobs();
        Assert.Equal(Mail(_borin), Letters("sessionReminder")[^1].UserMail);
        _world.Time.Now = Friday.AddHours(-1);
        await _world.RunJobs();
        Assert.Equal([Mail(_borin), Mail(_gm)], Letters("sessionReminder").Skip(2).Select(l => l.UserMail));
        // The one before gives way to the one that is nearer.
        Assert.Single(await Notices(_gm, NotificationKind.SessionReminder));
    }

    [Fact]
    public async Task AServiceThatWasAway_DoesNotRemindOfWhatIsLate()
    {
        await _world.Ok(_gm, Plan());
        _world.Time.Now = Friday.AddHours(-2);
        await _world.RunJobs();
        Assert.Empty(Letters("sessionReminder"));
        _world.Time.Now = Friday.AddHours(1);
        await _world.RunJobs();
        Assert.Empty(Letters("sessionReminder"));
        Assert.Equal(0, await _world.Data(d => d.Jobs.CountAsync(j => j.DoneAt == null)));
    }

    [Fact]
    public async Task TheSilentAreAsked_AndThePlannerHearsWhoComes()
    {
        var id = await _world.Ok(_gm, Plan(min: 2, answerHours: 48));
        await Answer(_lira, id, AnswerKind.Going);

        Assert.Equal(1, await _world.Ok(_gm, new NudgeSessionCommand { Id = id }));
        Assert.Equal("schedule.nudged-recently", await _world.No(_gm, new NudgeSessionCommand { Id = id }));
        Assert.Equal(Mail(_borin), Assert.Single(Letters("sessionUnanswered")).UserMail);

        // A day before the answers are due.
        _world.Time.Now = Friday.AddHours(-72);
        await _world.RunJobs();
        Assert.Equal(2, Letters("sessionUnanswered").Count);
        Assert.Single(await Notices(_borin, NotificationKind.SessionUnanswered));

        _world.Time.Now = Friday.AddHours(-48);
        await _world.RunJobs();
        var tally = Assert.Single(await Notices(_gm, NotificationKind.SessionTally));
        Assert.Equal(("1", "0", "0", "1"), (tally.Args!["going"], tally.Args["maybe"], tally.Args["notGoing"], tally.Args["silent"]));
        Assert.Equal((1, 2), (Assert.Single(Letters("sessionTally")).Going, Letters("sessionTally")[0].MinPlayers!.Value));

        await Answer(_borin, id, AnswerKind.Maybe);
        Assert.Empty(await Notices(_borin, NotificationKind.SessionUnanswered));
        Pass(TimeSpan.FromHours(12));
        Assert.Equal("schedule.everyone-answered", await _world.No(_gm, new NudgeSessionCommand { Id = id }));
    }

    [Fact]
    public async Task APlayerOffersTheTimes_AllVote_AndTheGameMasterChooses()
    {
        var times = new[] { Friday, Friday.AddDays(1), Friday.AddDays(2) };
        var start = new StartPollCommand { CampaignId = _campaign, Title = "Когда?", Minutes = 180, TimeZone = "Europe/Warsaw", Times = times.Select(t => new DateTimeOffset(t)).ToArray(), ClosesAt = Friday.AddDays(-1) };
        var id = await _world.Ok(_lira, start);
        Assert.Equal(3, Assert.Single(Letters("pollStarted"), l => l.UserMail == Mail(_gm)).Dates.Count);

        var poll = Assert.Single((await Schedule(_borin)).Polls);
        Assert.Equal((false, false, true), (poll.CanSettle, poll.CanDrop, poll.TakesVotes));
        await _world.Ok(_borin, new VotePollCommand { Id = id, Votes = [new(poll.Options[0].Id, VoteKind.No), new(poll.Options[1].Id, VoteKind.IfNeeded)] });
        await _world.Ok(_borin, new VotePollCommand { Id = id, Votes = [new(poll.Options[1].Id, VoteKind.IfNeeded), new(poll.Options[2].Id, VoteKind.Yes)] });
        poll = await _world.Ok(_borin, new GetSessionPollQuery { Id = id });
        Assert.Equal([1, 2, 2], poll.Options.Select(o => o.Votes.Length));

        _world.Time.Now = Friday.AddDays(-1);
        await _world.RunJobs();
        Assert.Single(await Notices(_gm, NotificationKind.PollEnded));
        Assert.Equal("schedule.poll-closed", await _world.No(_borin, new VotePollCommand { Id = id, Votes = [] }));
        Assert.Equal("permission.denied", await _world.No(_lira, new SettlePollCommand { Id = id, OptionId = poll.Options[1].Id }));

        var session = await Session(await _world.Ok(_gm, new SettlePollCommand { Id = id, OptionId = poll.Options[1].Id, Place = "Стол" }));
        Assert.Equal((times[1], "Когда?", "Стол", 180), (session.StartsAt, session.Title, session.Place, session.Minutes));
        Assert.Equal([("Mira", AnswerKind.Going), ("Borin", AnswerKind.Maybe), ("Lira", AnswerKind.Going)], session.Answers.Select(a => (a.Person.UserName, a.Answer!.Value)));
        Assert.Empty((await Schedule(_gm)).Polls);
        Assert.Equal(2, Letters("pollSettled").Count);
        Assert.Equal("schedule.poll-closed", await _world.No(_gm, new SettlePollCommand { Id = id, OptionId = poll.Options[0].Id }));

        var other = await _world.Ok(_borin, new StartPollCommand { CampaignId = _campaign, Minutes = 60, TimeZone = "UTC", Times = [Friday.AddDays(9)] });
        Assert.Equal("permission.denied", await _world.No(_lira, new DropPollCommand { Id = other }));
        await _world.Ok(_borin, new DropPollCommand { Id = other });
        Assert.Empty((await Schedule(_gm)).Polls);
        Assert.Equal("schedule.poll-closes-wrong", await _world.No(_lira, start));
        _world.Time.Now = Friday;
        Assert.Equal("schedule.in-past", await _world.No(_lira, start));
    }

    [Fact]
    public async Task BusyTimes_AreSeenByTheParty_WithoutTheReason()
    {
        var other = Campaign("Другая", (_borin, "master"), (_lira, "player"));
        var elsewhere = await _world.Ok(_borin, Plan(Friday.AddDays(3), campaign: other));
        await Answer(_lira, elsewhere, AnswerKind.Maybe);
        var busy = await _world.Ok(_lira, new AddBusyTimeCommand { From = Friday.AddHours(-3), To = Friday.AddHours(2), Note = "Врач" });
        Assert.Equal("Врач", Assert.Single((await Schedule(_lira)).Busy).Note);
        Assert.Empty((await Schedule(_gm)).Busy);

        Task<GetPartyAvailabilityQuery.Member[]> Available() => _world.Ok(_gm, new GetPartyAvailabilityQuery { CampaignId = _campaign, From = Now, To = Now.AddDays(30) });
        var party = (await Available()).ToDictionary(m => m.UserId, m => m.Busy);
        Assert.Equal(Friday.AddHours(-3), Assert.Single(party[_lira]).From);
        Assert.Equal(Friday.AddDays(3), Assert.Single(party[_borin]).From);
        Assert.Empty(party[_gm]);

        Assert.Equal("schedule.busy-time-not-found", await _world.No(_gm, new DeleteBusyTimeCommand { Id = busy }));
        await _world.Ok(_lira, new DeleteBusyTimeCommand { Id = busy });
        Assert.Empty((await Available()).Single(m => m.UserId == _lira).Busy);
    }

    [Fact]
    public async Task TheCalendarsAddress_IsASecret_ThatCanBeRenewed()
    {
        var id = await _world.Ok(_gm, Plan());
        var refused = await _world.Ok(_gm, Plan(Friday.AddDays(1)));
        await Answer(_lira, refused, AnswerKind.NotGoing);
        Assert.Equal("", await _world.Ok(_lira, new GetCalendarKeyQuery()));
        var key = await _world.Ok(_lira, new RenewCalendarKeyCommand());
        Assert.Equal(key, await _world.Ok(_lira, new GetCalendarKeyQuery()));

        var calendar = await _world.Ok(null, new GetCalendarQuery { Key = key });
        Assert.Contains($"UID:{id}@", calendar);
        Assert.DoesNotContain($"UID:{refused}@", calendar);
        await _world.Ok(_lira, new RenewCalendarKeyCommand());
        foreach (var wrong in new[] { key, "", null! })
            Assert.Equal("schedule.calendar-not-found", await _world.No(null, new GetCalendarQuery { Key = wrong }));
    }

    [Fact]
    public async Task TheMembership_FollowsTheEvent_AndAnOlderOneChangesNothing()
    {
        var id = await _world.Ok(_gm, Plan());
        await Answer(_lira, id, AnswerKind.Going);
        Task Apply(long version, params (Guid User, string Role)[] members)
            => _world.Ok(null, new ApplyMembershipCommand { Membership = new(_campaign, version, members.Select(m => new ICampaigns.Member(m.User, m.Role)).ToList()) });

        await Apply(5, (_gm, "master"), (_borin, "player"));
        await Apply(4, (_gm, "master"), (_borin, "player"), (_lira, "player"));
        Assert.Equal(["Mira", "Borin"], (await Session(id)).Answers.Select(a => a.Person.UserName));
        Assert.Equal("schedule.session-not-found", await _world.No(_lira, new GetPlannedSessionQuery { Id = id }));
        // Back again, they are asked anew.
        await Apply(6, (_gm, "master"), (_borin, "player"), (_lira, "player"));
        Assert.Null((await Session(id, _lira)).MyAnswer);
        Assert.Equal("Корона", (await Session(id)).Campaign);
    }

    [Fact]
    public async Task TheCampaignService_IsAskedNowAndThen_AndIsMissedByNobody()
    {
        Assert.Equal(["Корона"], (await Schedule(_lira)).Campaigns.Select(c => c.Title));
        var asked = _world.CampaignsAsked;
        await Schedule(_lira);
        Assert.Equal(asked, _world.CampaignsAsked);

        await _world.Ok(_gm, Plan());
        _world.Campaigns[_campaign] = ("Корона теней", _world.Campaigns[_campaign].Members, 1);
        Pass(CampaignChecks.Every);
        Assert.Equal("Корона теней", Assert.Single((await Schedule(_lira)).Sessions).Campaign);

        // One created since is known by its event at once, but not its title.
        var tower = Campaign("Башня", (_gm, "master"), (_lira, "player"));
        await _world.Ok(null, new ApplyMembershipCommand { Membership = new(tower, 1, _world.Campaigns[tower].Members) });
        Assert.Equal(["Башня", "Корона теней"], (await Schedule(_lira)).Campaigns.Select(c => c.Title));
        _world.Campaigns.Remove(tower, out _);

        // Silent, it is no word that the campaigns are gone.
        Pass(CampaignChecks.Every);
        _world.CampaignsAway = true;
        Assert.Single((await Schedule(_gm)).Sessions);

        // Deleted there, it is deleted here, with its sessions and their jobs.
        _world.CampaignsAway = false;
        _world.Campaigns.Clear();
        Assert.Empty((await Schedule(_gm)).Sessions);
        Assert.Equal((0, 0), (await _world.Data(d => d.PlannedSessions.CountAsync()), await _world.Data(d => d.Jobs.CountAsync())));
    }

    [Fact]
    public async Task ACampaignDeletedBeforeItsTitleWasKnown_IsDroppedOnce_ByAllWhoLookAtTheSameTime()
    {
        for (var i = 0; i < 10; i++)
        {
            await _world.Ok(null, new ApplyMembershipCommand { Membership = new(Guid.NewGuid(), 1, [new(_gm, "master")]) });
            foreach (var seen in await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Schedule(_gm))))
                Assert.Equal(["Корона"], seen.Campaigns.Select(c => c.Title));
        }
    }

    [Fact]
    public async Task WhoDeletesTheAccount_LeavesTheSchedule()
    {
        var id = await _world.Ok(_gm, Plan());
        await Answer(_lira, id, AnswerKind.Going);
        await _world.Ok(null, new DeleteUserDataCommand { IsSystemRequest = true, UserId = _lira });
        Assert.Equal(["Mira", "Borin"], (await Session(id)).Answers.Select(a => a.Person.UserName));
        await _world.Ok(null, new DeleteUserDataCommand { IsSystemRequest = true, UserId = _gm });
        Assert.Equal((0, 0), (await _world.Data(d => d.PlannedSessions.CountAsync()), await _world.Data(d => d.Jobs.CountAsync())));
    }

    [Fact]
    public async Task AJobThatFails_IsTriedLater_AndTheOthersAreDoneMeanwhile()
    {
        await _world.PrepareJobs();
        await _world.PrepareJobs();
        await _world.Ok(_gm, Plan());
        // No handler knows such a kind.
        await _world.Data(async d => { d.Jobs.Add(Job.Of((JobKind)99, Guid.NewGuid(), Now)); await d.SaveChangesAsync(default); });
        _world.Time.Now = Friday.AddDays(-1);
        await _world.RunJobs();
        Assert.NotEmpty(Letters("sessionReminder"));
        var failed = await _world.Data(d => d.Jobs.SingleAsync(j => j.Kind == (JobKind)99));
        Assert.Equal((1, Now.AddMinutes(1), true), (failed.Attempts, failed.DueAt, failed.Error is not null));
        // The daily one is one, and has its next day.
        Assert.Equal(Now.AddDays(1), (await _world.Data(d => d.Jobs.SingleAsync(j => j.Kind == JobKind.Sweep))).DueAt);
    }

    [Fact]
    public async Task TheNextSessions_AreOfAllOrOfOneCampaign_AndTheSettingsAreKept()
    {
        var other = Campaign("Другая", (_borin, "master"), (_lira, "player"));
        await _world.Ok(_gm, Plan(repeat: new(RepeatKind.Weekly, Count: 3)));
        await _world.Ok(_borin, Plan(Friday.AddDays(1), campaign: other));
        Assert.Equal(["Корона", "Другая"], (await _world.Ok(_lira, new GetUpcomingSessionsQuery { Take = 2 })).Select(s => s.Campaign));
        Assert.Equal(["Другая"], (await _world.Ok(_lira, new GetUpcomingSessionsQuery { CampaignId = other })).Select(s => s.Campaign));

        var settings = await _world.Ok(_lira, new GetSettingsQuery());
        Assert.Equal((null, true, true, true), (settings.Locale, settings.NotifySessions, settings.MailSessions, settings.MailReminders));
        Assert.Equal([60, 1440], settings.ReminderLeads);
        Assert.Equal("validation.failed", await _world.No(_lira, new UpdateSettingsCommand { ReminderLeads = [7] }));
        Assert.Equal("validation.failed", await _world.No(_lira, new UpdateSettingsCommand { Locale = "xx" }));
        Assert.Equal("validation.failed", await _world.No(_lira, new UpdateSettingsCommand { Locale = "it" }));
        foreach (var locale in new[] { "en", "ru", "es", "fr", "de", "pl" })
        {
            await _world.Ok(_lira, new UpdateSettingsCommand { Locale = locale });
            Assert.Equal(locale, (await _world.Ok(_lira, new GetSettingsQuery())).Locale);
        }
        await _world.Ok(_lira, new UpdateSettingsCommand { ReminderLeads = [] });
        Assert.Empty((await _world.Ok(_lira, new GetSettingsQuery())).ReminderLeads);
    }

    // ---- The plan of a session and the table that plays it ----

    private Task Link(Guid? plan, Guid table, Guid? user = null)
        => _world.Ok(user ?? _gm, new LinkGameSessionCommand { CampaignId = _campaign, PlanId = plan, GameSessionId = table });
    private Task<Guid?> TableOf(Guid session) => _world.Data(d => d.PlannedSessions.Where(s => s.Id == session).Select(s => s.GameSessionId).SingleAsync());
    // As session-played brings it: who sat there doesn't matter here.
    private Task Played(Guid table) => _world.Ok(null, new RecordPlayedSessionCommand { SessionId = table, Seats = [] });

    [Fact]
    public async Task ThePlan_IsSeenByWhoRunsTheGame_AndIsChangedWithoutAWord()
    {
        var (plan, other) = (Guid.NewGuid(), Guid.NewGuid());
        var co = await _world.User("Taisa");
        _world.Campaigns[_campaign].Members.Add(new(co, "co_master", Permissions: ["schedule.cancel"]));
        var id = await _world.Ok(_gm, Plan(plan: plan));

        Assert.Equal(plan, (await Session(id)).PlanId);
        Assert.Equal(plan, (await Session(id, co)).PlanId);
        Assert.Null((await Session(id, _lira)).PlanId);
        Assert.Null(Assert.Single((await Schedule(_lira)).Sessions).PlanId);
        Assert.Null(Assert.Single(await _world.Ok(_lira, new GetUpcomingSessionsQuery())).PlanId);

        var (notices, published) = (await _world.Data(d => d.Notifications.CountAsync()), _world.Published.Count);
        _world.Told.Clear();
        await _world.Ok(_gm, new SetSessionPlanCommand { Id = id, PlanId = other });
        Assert.Equal(other, (await Session(id)).PlanId);
        Assert.Equal((notices, published), (await _world.Data(d => d.Notifications.CountAsync()), _world.Published.Count));
        // Only those who see the plan read the schedule again.
        Assert.Equal([(_gm, "schedule"), (co, "schedule")], _world.Told.OrderBy(t => t.User == co));

        Assert.Equal("permission.denied", await _world.No(co, new SetSessionPlanCommand { Id = id, PlanId = plan }));
        Assert.Equal("permission.denied", await _world.No(_lira, new SetSessionPlanCommand { Id = id, PlanId = plan }));
        await _world.Ok(_gm, new SetSessionPlanCommand { Id = id });
        Assert.Null((await Session(id)).PlanId);
    }

    [Fact]
    public async Task ASeries_TakesThePlan_OnItsFirstDateOnly()
    {
        var plan = Guid.NewGuid();
        await _world.Ok(_gm, Plan(repeat: new(RepeatKind.Weekly, Count: 3), plan: plan));
        Assert.Equal([plan, null, null], (await Schedule(_gm)).Sessions.OrderBy(s => s.StartsAt).Select(s => s.PlanId));
    }

    [Fact]
    public async Task TheTable_PlaysTheEarliestSessionOfItsPlan_ThatIsNotOver_AndMarksItPlayed()
    {
        var plan = Guid.NewGuid();
        var over = await _world.Ok(_gm, Plan(Now.AddHours(1), plan: plan));
        var later = await _world.Ok(_gm, Plan(Friday.AddDays(7), plan: plan));
        // Planned after, sooner all the same.
        var first = await _world.Ok(_gm, Plan(Friday, plan: plan));
        var unplanned = await _world.Ok(_gm, Plan(Friday.AddDays(-1)));
        Pass(TimeSpan.FromHours(6));

        var table = Guid.NewGuid();
        await Link(plan, table);
        Assert.Equal([null, null, table, null], [await TableOf(over), await TableOf(later), await TableOf(first), await TableOf(unplanned)]);

        _world.Told.Clear();
        await Played(table);
        Assert.Equal(SessionState.Played, (await Session(first, _lira)).State);
        Assert.Equal(SessionState.Planned, (await Session(later)).State);
        Assert.DoesNotContain(first, (await _world.Ok(_lira, new GetUpcomingSessionsQuery { Take = 10 })).Select(s => s.Id));
        Assert.Empty(await _world.Data(d => d.Jobs.Where(j => j.SubjectId == first).ToListAsync()));
        Assert.Contains((_lira, "schedule"), _world.Told);

        // Brought again: nothing else is marked.
        await Played(table);
        Assert.Equal([SessionState.Played, SessionState.Planned], [(await Session(first)).State, (await Session(later)).State]);

        // The next evening of the same plan is the next table's.
        var next = Guid.NewGuid();
        await Link(plan, next);
        Assert.Equal((table, next), (await TableOf(first), await TableOf(later)));
    }

    [Fact]
    public async Task AnotherPlanAtTheTable_TakesTheLinkAway_EvenWithNothingPlannedForIt()
    {
        var (plan, other) = (Guid.NewGuid(), Guid.NewGuid());
        var id = await _world.Ok(_gm, Plan(plan: plan));
        var table = Guid.NewGuid();
        await Link(plan, table);
        await Link(other, table);
        Assert.Null(await TableOf(id));

        await Link(plan, table);
        var otherId = await _world.Ok(_gm, Plan(Friday.AddDays(2), plan: other));
        await Link(other, table);
        Assert.Equal((null, table), (await TableOf(id), await TableOf(otherId)));
        await Played(table);
        Assert.Equal((SessionState.Planned, SessionState.Played), ((await Session(id)).State, (await Session(otherId)).State));
    }

    // Review of wave 3: a plan chosen at a table by mistake and taken off must not leave its evening to be marked played.
    [Fact]
    public async Task APlanTakenOffTheTable_TakesItsLinkAway_AndLinksNothingElse()
    {
        var plan = Guid.NewGuid();
        var id = await _world.Ok(_gm, Plan(plan: plan));
        var unplanned = await _world.Ok(_gm, Plan(Friday.AddDays(-1)));
        var (table, otherTable) = (Guid.NewGuid(), Guid.NewGuid());
        var played = await _world.Ok(_gm, Plan(Friday.AddDays(7), plan: Guid.NewGuid()));
        await _world.Data(async d =>
        {
            var session = await d.PlannedSessions.SingleAsync(s => s.Id == played);
            session.Link(table);
            session.MarkPlayed();
            await d.SaveChangesAsync(default);
        });
        var elsewhere = await _world.Ok(_gm, Plan(Friday.AddDays(14), plan: plan));
        await Link(plan, table);
        await _world.Data(async d =>
        {
            (await d.PlannedSessions.SingleAsync(s => s.Id == elsewhere)).Link(otherTable);
            await d.SaveChangesAsync(default);
        });

        await Link(null, table);
        Assert.Equal([null, null, table, otherTable], [await TableOf(id), await TableOf(unplanned), await TableOf(played), await TableOf(elsewhere)]);

        await Played(table);
        Assert.Equal([SessionState.Planned, SessionState.Planned], [(await Session(id)).State, (await Session(unplanned)).State]);
        Assert.Contains(id, (await _world.Ok(_lira, new GetUpcomingSessionsQuery { Take = 10 })).Select(s => s.Id));
    }

    [Fact]
    public async Task AnEmptyPlanId_IsRefused_NoneIsNot()
    {
        var id = await _world.Ok(_gm, Plan());
        Assert.Equal("validation.failed", await _world.No(_gm, new SetSessionPlanCommand { Id = id, PlanId = Guid.Empty }));
        Assert.Equal("validation.failed", await _world.No(_gm, Plan(plan: Guid.Empty)));
        Assert.Equal("validation.failed", await _world.No(_gm, new LinkGameSessionCommand { CampaignId = _campaign, PlanId = Guid.Empty, GameSessionId = Guid.NewGuid() }));
        await _world.Ok(_gm, new SetSessionPlanCommand { Id = id, PlanId = null });
    }

    [Fact]
    public async Task AGameThatRanOverItsTime_KeepsItsSession_WhenThePlanIsOpenedAgain()
    {
        var plan = Guid.NewGuid();
        var tonight = await _world.Ok(_gm, Plan(Now.AddHours(1), plan: plan));
        var friday = await _world.Ok(_gm, Plan(plan: plan));
        var table = Guid.NewGuid();
        await Link(plan, table);
        Pass(TimeSpan.FromHours(6));
        await Link(plan, table);
        Assert.Equal((table, null), (await TableOf(tonight), await TableOf(friday)));
    }

    [Fact]
    public async Task OnlyWhoRunsTheGame_LinksATable_ACoMasterWithoutTheSchedulesRightToo()
    {
        var plan = Guid.NewGuid();
        var co = await _world.User("Eldwin");
        _world.Campaigns[_campaign].Members.Add(new(co, "co_master", Permissions: ["session.lead"]));
        var stranger = await _world.User("Zefir");
        var id = await _world.Ok(_gm, Plan(plan: plan));

        Assert.Equal("permission.denied", await _world.No(_lira, new LinkGameSessionCommand { CampaignId = _campaign, PlanId = plan, GameSessionId = Guid.NewGuid() }));
        Assert.Equal("campaign.not-found", await _world.No(stranger, new LinkGameSessionCommand { CampaignId = _campaign, PlanId = plan, GameSessionId = Guid.NewGuid() }));
        Assert.Null(await TableOf(id));

        var table = Guid.NewGuid();
        await Link(plan, table, co);
        Assert.Equal(table, await TableOf(id));
    }

    [Fact]
    public async Task APlayedSession_IsNotChangedAnsweredNudgedRestoredOrGivenAnotherPlan_ThoughItsDateIsAhead()
    {
        var plan = Guid.NewGuid();
        var id = await _world.Ok(_gm, Plan(plan: plan));
        var table = Guid.NewGuid();
        await Link(plan, table);
        await Played(table);
        var seen = await Session(id);
        Assert.True(seen.StartsAt > Now);

        Assert.Equal("schedule.session-over", await _world.No(_gm, Change(seen, place: "Стол")));
        Assert.Equal("schedule.session-over", await _world.No(_lira, new AnswerSessionCommand { Id = id, Answer = AnswerKind.Going }));
        Assert.Equal("schedule.session-over", await _world.No(_gm, new NudgeSessionCommand { Id = id }));
        Assert.Equal("schedule.session-over", await _world.No(_gm, new RestoreSessionCommand { Id = id }));
        Assert.Equal("schedule.session-over", await _world.No(_gm, new SetSessionPlanCommand { Id = id, PlanId = Guid.NewGuid() }));
        // Cancel takes the planned ones only: a played one stays played.
        await _world.Ok(_gm, new CancelSessionCommand { Id = id });
        Assert.Equal((SessionState.Played, plan), ((await Session(id)).State, (await Session(id)).PlanId));
    }
}
