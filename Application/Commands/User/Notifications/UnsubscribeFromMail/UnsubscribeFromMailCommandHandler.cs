using Application.Core.Notifications;
using Application.Interfaces.Data;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Notifications.UnsubscribeFromMail;

public class UnsubscribeFromMailCommandHandler(IUserData data, UnsubscribeKeys keys)
    : IRequestHandler<UnsubscribeFromMailCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(UnsubscribeFromMailCommand request, CancellationToken cancellationToken)
    {
        if (keys.Read(request.Key ?? string.Empty) is not { } mailKey
            || await data.NotificationSettings.Where(s => s.MailKey == mailKey)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.MailEnabled, false), cancellationToken) == 0)
            return Refusal.UnsubscribeKeyInvalid;
        return Unit.Default;
    }
}
