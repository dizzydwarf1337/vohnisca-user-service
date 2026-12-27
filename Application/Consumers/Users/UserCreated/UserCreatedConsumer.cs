using Application.Commands.Admin.Notifications.SendNotification;
using Application.Commands.User.Users.CreateUserData;
using Application.Core.Extensions;
using Domain.Models.Notifications.Enums;
using MassTransit;
using MediatR;

namespace Application.Consumers.Users.UserCreated;

public class UserCreatedConsumer(IMediator mediator) : IConsumer<UserCreatedEvent>
{
    public async Task Consume(ConsumeContext<UserCreatedEvent> context)
    {
        // Not a word the auth service would send again right.
        if (!Guid.TryParse(context.Message.UserId, out var userId))
            return;

        await mediator.Send(new CreateUserDataCommand
        {
            IsSystemRequest = true,
            UserId = userId,
            UserName = context.Message.UserName,
            UserMail = context.Message.UserMail
        }).OrRedeliverAsync("MassTransit:user-created");

        await mediator.Send(new SendNotificationCommand
        {
            IsSystemRequest = true,
            UserId = userId,
            Kind = NotificationKind.Welcome,
            Title = "Account created successfully",
            Content = "Thank you for joining Vohnisca! Write your own story or join other players — it's all up to you."
        }).OrRedeliverAsync("MassTransit:user-created");
    }
}
