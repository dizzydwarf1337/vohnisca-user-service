using Application.Events;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Settings.UpdateSettings;

public class UpdateSettingsCommandHandler(IUserData data, IPublishEndpoint publishEndpoint) : IRequestHandler<UpdateSettingsCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(UpdateSettingsCommand command, CancellationToken cancellationToken)
    {
        var user = await data.Users.FirstOrDefaultAsync(u => u.Id == command.AuthorizeData.UserId, cancellationToken);
        if (user is null)
            return Refusal.MeNotFound;

        var wasPrivate = user.UserSettings.IsPrivate;
        user.Configure(s =>
        {
            s.IsPrivate = command.IsPrivate ?? s.IsPrivate;
            s.HideOnline = command.HideOnline ?? s.HideOnline;
            s.HideCampaigns = command.HideCampaigns ?? s.HideCampaigns;
            s.HideStats = command.HideStats ?? s.HideStats;
            s.FriendRequests = command.FriendRequests ?? s.FriendRequests;
            s.NotifyFriendRequests = command.NotifyFriendRequests ?? s.NotifyFriendRequests;
            s.NotifyFriendAccepted = command.NotifyFriendAccepted ?? s.NotifyFriendAccepted;
            s.Locale = command.Locale ?? s.Locale;
            s.TimeZone = command.TimeZone ?? s.TimeZone;
            s.NotifySessions = command.NotifySessions ?? s.NotifySessions;
            s.MailSessions = command.MailSessions ?? s.MailSessions;
            s.MailReminders = command.MailReminders ?? s.MailReminders;
            s.ReminderLeads = command.ReminderLeads is { } leads ? ReminderLeadsExtensions.Of(leads) : s.ReminderLeads;
        });

        // The other services keep a copy of it.
        if (wasPrivate != user.UserSettings.IsPrivate)
            await publishEndpoint.Publish(new UserProfileDataChangedEvent(user.Id, user.UserName, user.ProfilePicturePath, user.UserSettings.IsPrivate), cancellationToken);
        await data.SaveChangesAsync(cancellationToken);
        return Unit.Default;
    }
}
