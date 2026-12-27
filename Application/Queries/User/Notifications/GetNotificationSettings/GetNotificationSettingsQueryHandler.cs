using Application.Core.Notifications;
using Application.Interfaces.Data;
using Domain.Models.Notifications;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Notifications.GetNotificationSettings;

public class GetNotificationSettingsQueryHandler(IUserData data)
    : IRequestHandler<GetNotificationSettingsQuery, Either<Error, NotificationSettingsView>>
{
    public async Task<Either<Error, NotificationSettingsView>> Handle(GetNotificationSettingsQuery request, CancellationToken cancellationToken)
    {
        var me = request.AuthorizeData.UserId;
        var mine = await data.NotificationSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == me, cancellationToken);
        // Who has changed nothing has none: they are as by default.
        return NotificationSettingsView.Of(mine ?? new NotificationSettings(me));
    }
}
