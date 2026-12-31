using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;

namespace Tests;

// The plan of a planned session and the table that plays it.
public class PlannedSessionTests
{
    private static readonly DateTime Now = new(2027, 1, 4, 12, 0, 0, DateTimeKind.Utc);

    private static PlannedSession Session() => PlannedSession.Of(Guid.NewGuid(), Guid.NewGuid(), new SessionTerms { Minutes = 240 }, Now.AddDays(4), "UTC", Now);

    [Fact]
    public void AnotherPlan_TakesTheTableAway_TheSameOneKeepsIt()
    {
        var (plan, table) = (Guid.NewGuid(), Guid.NewGuid());
        var session = Session();
        session.SetPlan(plan);
        session.Link(table);

        session.SetPlan(plan);
        Assert.Equal(table, session.GameSessionId);

        session.SetPlan(Guid.NewGuid());
        Assert.Null(session.GameSessionId);
    }

    [Fact]
    public void ThePlanAndTheTable_AreNotNewsForACalendar_PlayedIs()
    {
        var session = Session();
        session.SetPlan(Guid.NewGuid());
        session.Link(Guid.NewGuid());
        Assert.Equal(0, session.Revision);

        session.MarkPlayed();
        Assert.Equal((SessionState.Played, 1), (session.State, session.Revision));
    }

    [Fact]
    public void ASeries_WritesItsDates_WithoutAPlan()
    {
        var series = SessionSeries.Of(Guid.NewGuid(), Guid.NewGuid(), new SessionTerms { Minutes = 240 }, Now.AddDays(4), "UTC", RepeatKind.Weekly, 1, null, null, 3);
        Assert.All(series.Write(Now), s => Assert.Equal((null, null), (s.PlanId, s.GameSessionId)));
    }
}
