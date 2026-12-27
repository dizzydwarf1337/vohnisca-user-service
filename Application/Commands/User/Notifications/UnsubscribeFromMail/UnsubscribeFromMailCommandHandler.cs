using Application.Core.Notifications;
using Domain.Common;
using Domain.Interfaces.Notifications;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Notifications.UnsubscribeFromMail;

public class UnsubscribeFromMailCommandHandler(INotificationRepository notifications, UnsubscribeKeys keys)
    : IRequestHandler<UnsubscribeFromMailCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(UnsubscribeFromMailCommand request, CancellationToken cancellationToken)
    {
        if (keys.Read(request.Key ?? string.Empty) is not { } mailKey || !await notifications.UnsubscribeAsync(mailKey, cancellationToken))
            return Refusal.UnsubscribeKeyInvalid;
        return Unit.Default;
    }
}
