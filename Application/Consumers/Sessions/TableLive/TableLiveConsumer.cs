using Application.Commands.Play.SeatTable;
using Application.Core.Extensions;
using MassTransit;
using MediatR;

namespace Application.Consumers.Sessions.TableLive;

public class TableLiveConsumer(IMediator mediator) : IConsumer<TableLiveEvent>
{
    public Task Consume(ConsumeContext<TableLiveEvent> context)
        => mediator.Send(new SeatTableCommand
        {
            IsSystemRequest = true,
            SessionId = context.Message.SessionId,
            CampaignTitle = context.Message.CampaignTitle,
            UserIds = context.Message.UserIds,
        }).OrRedeliverAsync("MassTransit:table-live");
}
