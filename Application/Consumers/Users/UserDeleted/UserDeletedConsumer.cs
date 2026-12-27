using Application.Commands.User.Users.DeleteUserData;
using Application.Core.Extensions;
using MassTransit;
using MediatR;

namespace Application.Consumers.Users.UserDeleted;

public class UserDeletedConsumer(IMediator mediator) : IConsumer<UserDeletedEvent>
{
    public Task Consume(ConsumeContext<UserDeletedEvent> context)
        => mediator.Send(new DeleteUserDataCommand
        {
            IsSystemRequest = true,
            UserId = context.Message.UserId,
        }).OrRedeliverAsync("MassTransit:user-deleted");
}
