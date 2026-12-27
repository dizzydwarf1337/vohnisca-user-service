using Application.Commands.User.Users.ChangeUserEmail;
using Application.Core.Extensions;
using MassTransit;
using MediatR;

namespace Application.Consumers.Users.UserEmailChanged;

public class UserEmailChangedConsumer(IMediator mediator) : IConsumer<UserEmailChangedEvent>
{
    public Task Consume(ConsumeContext<UserEmailChangedEvent> context)
        => mediator.Send(new ChangeUserEmailCommand
        {
            IsSystemRequest = true,
            UserId = context.Message.UserId,
            UserMail = context.Message.UserMail,
        }).OrRedeliverAsync("MassTransit:user-email-changed");
}
