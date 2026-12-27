using Application.Commands.Schedule.ApplyMembership;
using Application.Core.Extensions;
using Application.Interfaces.Campaigns;
using MassTransit;
using MediatR;

namespace Application.Consumers.Campaigns.MemberChanged;

public class CampaignMemberChangedConsumer(IMediator mediator) : IConsumer<CampaignMemberChangedEvent>
{
    public Task Consume(ConsumeContext<CampaignMemberChangedEvent> context)
        => mediator.Send(new ApplyMembershipCommand
        {
            Membership = new ICampaigns.Membership(context.Message.CampaignId, context.Message.MembershipVersion, context.Message.Members),
        }).OrRedeliverAsync("MassTransit:campaign-member-changed");
}
