using Application.Commands.Play.RecordPlayedSession;
using Application.Core.Extensions;
using Domain.Models.Play;
using MassTransit;
using MediatR;

namespace Application.Consumers.Sessions.SessionPlayed;

public class SessionPlayedConsumer(IMediator mediator) : IConsumer<SessionPlayedEvent>
{
    public Task Consume(ConsumeContext<SessionPlayedEvent> context)
        => mediator.Send(new RecordPlayedSessionCommand
        {
            IsSystemRequest = true,
            SessionId = context.Message.SessionId,
            Seats = context.Message.Seats.DistinctBy(s => s.UserId).Select(s => new PlayedSession
            {
                SessionId = context.Message.SessionId,
                UserId = s.UserId,
                CampaignId = context.Message.CampaignId,
                CampaignTitle = context.Message.CampaignTitle,
                AsGm = s.Gm,
                CharacterId = s.CharacterId,
                StartedAt = context.Message.StartedAt.ToUniversalTime(),
                EndedAt = context.Message.EndedAt.ToUniversalTime(),
                Minutes = Math.Max(0, (int)(context.Message.EndedAt - context.Message.StartedAt).TotalMinutes),
                DiceRolled = s.Dice,
                Twenties = s.Twenties,
                Ones = s.Ones,
                Fights = context.Message.Fights,
            }).ToList(),
        }).OrRedeliverAsync("MassTransit:session-played");
}
