using System.Globalization;
using System.Text.Json;
using Application.Core.Users;
using Application.Events;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Application.Queries.User.Notifications.GetNotifications;
using Domain.Models.Notifications;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Domain.Models.Users;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Application.Core.Schedule;

// Tells people of the schedule: a notification on the site and a letter, each by the reader's own settings. Say puts both
// into what is about to be saved; Tell, after the save, reaches the open pages.
public sealed class Herald(IUserData data, IUserNotifier notifier, IPublishEndpoint bus)
{
    // The sessions of a series named in one letter.
    private const int DatesInLetter = 10;

    // Those a letter is worth writing for; the rest is seen on the site.
    private static readonly HashSet<NotificationKind> Written =
    [
        NotificationKind.SessionPlanned, NotificationKind.SessionMoved, NotificationKind.SessionCancelled, NotificationKind.SessionRestored,
        NotificationKind.SessionReminder, NotificationKind.SessionUnanswered, NotificationKind.SessionTally,
        NotificationKind.PollStarted, NotificationKind.PollSettled, NotificationKind.PollEnded,
    ];

    private readonly List<(Guid User, Notification Notification, User? Actor)> _said = [];
    private readonly System.Collections.Generic.HashSet<Guid> _touched = [];

    public sealed record Word(NotificationKind Kind)
    {
        public User? By { get; init; }
        public DateTime? WasAt { get; init; }
        public string? Reason { get; init; }
        public AnswerKind? Answer { get; init; }
        // The other sessions the word is about too: a series, "this one and those after it".
        public IReadOnlyList<PlannedSession> Dates { get; init; } = [];
        public bool Letter { get; init; } = true;
    }

    public async Task Say(IEnumerable<Guid> to, PlannedSession session, Party party, Word word, CancellationToken ct)
    {
        var tally = Tally.Of(session, party);
        var letter = Written.Contains(word.Kind) && word.Letter;
        var calendar = letter && word.Kind is not (NotificationKind.SessionReminder or NotificationKind.SessionUnanswered or NotificationKind.SessionTally)
            ? ICalendar.Of(word.Dates.Count > 0 ? word.Dates : [session], _ => party.Title)
            : null;
        var args = Args(party, session.Terms.Title, session.StartsAt, word);
        args["minutes"] = session.Terms.Minutes.ToString(CultureInfo.InvariantCulture);
        if (word.Kind == NotificationKind.SessionTally)
            foreach (var (name, count) in new[] { ("going", tally.Going), ("maybe", tally.Maybe), ("notGoing", tally.NotGoing), ("silent", tally.Silent) })
                args[name] = count.ToString(CultureInfo.InvariantCulture);

        await Say(to, session.Id, word, args, letter, user => new ScheduleLetterEvent
        {
            TimeZone = user.UserSettings.TimeZone ?? session.TimeZone,
            SessionId = session.Id,
            Campaign = party.Title,
            Title = session.Terms.Title,
            Notes = session.Terms.Notes,
            Place = session.Terms.Place,
            StartsAt = session.StartsAt,
            WasAt = word.WasAt,
            Minutes = session.Terms.Minutes,
            Reason = word.Reason,
            AnswerBy = session.AnswerBy,
            Answer = session.Answers.FirstOrDefault(a => a.UserId == user.Id) is { } said ? Name(said.Kind) : null,
            Dates = word.Dates.Count > 1 ? word.Dates.Take(DatesInLetter).Select(s => s.StartsAt).ToList() : [],
            Repeats = word.Dates.Count > 1,
            Going = tally.Going, Maybe = tally.Maybe, NotGoing = tally.NotGoing, Silent = tally.Silent, MinPlayers = session.Terms.MinPlayers,
            Calendar = calendar,
        }, ct);
    }

    public Task Say(IEnumerable<Guid> to, SessionPoll poll, Party party, Word word, CancellationToken ct)
    {
        var times = poll.Options.Select(o => o.StartsAt).Order().ToList();
        return Say(to, poll.Id, word, Args(party, poll.Title, null, word), Written.Contains(word.Kind) && word.Letter, user => new ScheduleLetterEvent
        {
            TimeZone = user.UserSettings.TimeZone ?? poll.TimeZone,
            PollId = poll.Id,
            Campaign = party.Title,
            Title = poll.Title,
            Notes = poll.Notes,
            Minutes = poll.Minutes,
            AnswerBy = poll.ClosesAt,
            Dates = times,
        }, ct);
    }

    // The open pages of these read the schedule again.
    public void Touch(IEnumerable<Guid> users) => _touched.UnionWith(users);

    public async Task Save(CancellationToken ct)
    {
        await data.SaveChangesAsync(ct);
        await Tell();
    }

    public async Task Tell()
    {
        foreach (var (user, notification, actor) in _said)
            await notifier.Notified(user, notification.ToItem(actor));
        if (_touched.Count > 0)
            await notifier.ScheduleChanged([.. _touched]);
        _said.Clear();
        _touched.Clear();
    }

    private async Task Say(IEnumerable<Guid> to, Guid subject, Word word, Dictionary<string, string> args, bool letter,
        Func<User, ScheduleLetterEvent> write, CancellationToken ct)
    {
        foreach (var user in (await data.PeopleOf(to, ct)).Values.Where(u => u.Id != word.By?.Id))
        {
            var settings = user.UserSettings;
            if (settings.NotifySessions && Notification.Create(user.Id, Title(word.Kind), Content(args), NotificationType.Individual, word.Kind,
                    word.By?.Id, subject, args).Case is Notification notification)
            {
                data.Notifications.Add(notification);
                _said.Add((user.Id, notification, word.By));
            }
            if (letter && (word.Kind == NotificationKind.SessionReminder ? settings.MailReminders : settings.MailSessions))
                await bus.Publish(write(user) with
                {
                    Kind = Name(word.Kind),
                    UserMail = user.Email,
                    UserName = user.UserName,
                    Locale = settings.Locale ?? "en",
                    By = word.By?.UserName,
                }, ct);
        }
    }

    // What the notifications of it still ask for is no longer so.
    public async Task Forget(Guid subject, CancellationToken ct, params NotificationKind[] kinds)
        => data.Notifications.RemoveRange(await data.Notifications.Where(n => n.SubjectId == subject && !n.IsRead && kinds.Contains(n.Kind)).ToListAsync(ct));

    private static Dictionary<string, string> Args(Party party, string title, DateTime? startsAt, Word word)
    {
        var args = new Dictionary<string, string> { ["campaign"] = party.Title, ["title"] = title };
        if (startsAt is { } at) args["startsAt"] = Iso(at);
        if (word.WasAt is { } was) args["wasAt"] = Iso(was);
        if (word.Reason is { } reason) args["reason"] = reason.Length > 200 ? reason[..200] : reason;
        if (word.Answer is { } answer) args["answer"] = Name(answer);
        if (word.Dates.Count > 1) args["count"] = word.Dates.Count.ToString(CultureInfo.InvariantCulture);
        return args;
    }

    // English for whoever has no phrase for the kind.
    private static string Title(NotificationKind kind) => kind switch
    {
        NotificationKind.SessionPlanned => "A session is planned",
        NotificationKind.SessionMoved => "A session has moved",
        NotificationKind.SessionChanged => "A session has changed",
        NotificationKind.SessionCancelled => "A session is cancelled",
        NotificationKind.SessionRestored => "A session takes place after all",
        NotificationKind.SessionReminder => "A session is near",
        NotificationKind.SessionUnanswered => "Will you come?",
        NotificationKind.SessionAnswered => "An answer about a session",
        NotificationKind.SessionTally => "Who comes to the session",
        NotificationKind.PollStarted => "When shall we play?",
        NotificationKind.PollSettled => "The time is chosen",
        NotificationKind.PollEnded => "The votes are in",
        NotificationKind.PollDropped => "A poll is withdrawn",
        _ => kind.ToString(),
    };

    private static string Content(Dictionary<string, string> args)
        => string.Join(" · ", new[] { args["campaign"], args["title"], args.GetValueOrDefault("startsAt") }.Where(p => !string.IsNullOrEmpty(p)));

    private static string Iso(DateTime at) => at.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
    private static string Name<T>(T value) where T : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
}
