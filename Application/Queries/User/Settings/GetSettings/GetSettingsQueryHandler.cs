using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Settings.GetSettings;

public class GetSettingsQueryHandler(IUserData data) : IRequestHandler<GetSettingsQuery, Either<Error, GetSettingsQuery.Result>>
{
    public async Task<Either<Error, GetSettingsQuery.Result>> Handle(GetSettingsQuery query, CancellationToken cancellationToken)
    {
        var user = await data.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == query.AuthorizeData.UserId, cancellationToken);
        if (user is null)
            return Refusal.MeNotFound;
        var s = user.UserSettings;
        return new GetSettingsQuery.Result(s.IsPrivate, s.HideOnline, s.HideCampaigns, s.HideStats, s.FriendRequests, s.NotifyFriendRequests, s.NotifyFriendAccepted,
            s.Locale, s.TimeZone, s.NotifySessions, s.MailSessions, s.MailReminders, s.ReminderLeads.Minutes());
    }
}
