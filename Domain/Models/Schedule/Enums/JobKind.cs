namespace Domain.Models.Schedule.Enums;

public enum JobKind
{
    // The subject is a session; Arg is how many minutes before it.
    Remind,
    // Whoever hasn't answered is asked once more.
    AskAgain,
    // The answers are in: the one who runs the game is told who comes.
    Tally,
    // The subject is a series: its next dates are written.
    ExtendSeries,
    // The subject is a poll whose time is out.
    PollEnds,
    // The done jobs go.
    Sweep
}
