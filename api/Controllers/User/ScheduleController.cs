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
using Application.Queries.Public.GetCalendar;
using Application.Queries.User.Schedule.GetCalendarKey;
using Application.Queries.User.Schedule.GetPartyAvailability;
using Application.Queries.User.Schedule.GetPlannedSession;
using Application.Queries.User.Schedule.GetSchedule;
using Application.Queries.User.Schedule.GetSessionPoll;
using Application.Queries.User.Schedule.GetUpcomingSessions;
using MediatR;

namespace api.Controllers.User;

public class ScheduleController(IMediator mediator) : BaseController(mediator)
{
    public async Task<object> GetSchedule(GetScheduleQuery request) => await HandleRpcResponse(request);
    public async Task<object> GetUpcomingSessions(GetUpcomingSessionsQuery request) => await HandleRpcResponse(request);
    public async Task<object> GetPlannedSession(GetPlannedSessionQuery request) => await HandleRpcResponse(request);
    public async Task<object> GetSessionPoll(GetSessionPollQuery request) => await HandleRpcResponse(request);
    public async Task<object> GetPartyAvailability(GetPartyAvailabilityQuery request) => await HandleRpcResponse(request);

    public async Task<object> PlanSession(PlanSessionCommand request) => await HandleRpcResponse(request);
    public async Task<object> ChangeSession(ChangeSessionCommand request) => await HandleRpcResponse(request);
    public async Task<object> CancelSession(CancelSessionCommand request) => await HandleRpcResponse(request);
    public async Task<object> RestoreSession(RestoreSessionCommand request) => await HandleRpcResponse(request);
    public async Task<object> NudgeSession(NudgeSessionCommand request) => await HandleRpcResponse(request);
    public async Task<object> AnswerSession(AnswerSessionCommand request) => await HandleRpcResponse(request);
    public async Task<object> SetSessionPlan(SetSessionPlanCommand request) => await HandleRpcResponse(request);
    public async Task<object> LinkGameSession(LinkGameSessionCommand request) => await HandleRpcResponse(request);

    public async Task<object> StartPoll(StartPollCommand request) => await HandleRpcResponse(request);
    public async Task<object> VotePoll(VotePollCommand request) => await HandleRpcResponse(request);
    public async Task<object> SettlePoll(SettlePollCommand request) => await HandleRpcResponse(request);
    public async Task<object> DropPoll(DropPollCommand request) => await HandleRpcResponse(request);

    public async Task<object> AddBusyTime(AddBusyTimeCommand request) => await HandleRpcResponse(request);
    public async Task<object> DeleteBusyTime(DeleteBusyTimeCommand request) => await HandleRpcResponse(request);

    public async Task<object> GetCalendarKey() => await HandleRpcResponse(new GetCalendarKeyQuery());
    public async Task<object> RenewCalendarKey() => await HandleRpcResponse(new RenewCalendarKeyCommand());
    public async Task<object> GetCalendar(GetCalendarQuery request) => await HandleRpcResponse(request);
}
