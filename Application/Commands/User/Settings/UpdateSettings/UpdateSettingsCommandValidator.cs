using Application.Commands.User.Schedule;
using Domain.Models.Users.Enums;
using FluentValidation;

namespace Application.Commands.User.Settings.UpdateSettings;

public class UpdateSettingsCommandValidator : AbstractValidator<UpdateSettingsCommand>
{
    public static readonly string[] Locales = ["en", "ru", "es", "fr", "de", "pl"];

    public UpdateSettingsCommandValidator()
    {
        RuleFor(x => x.FriendRequests).IsInEnum();
        RuleFor(x => x.Locale).Must(l => l is null || Locales.Contains(l));
        RuleFor(x => x.TimeZone!).MustBeTimeZone().When(x => x.TimeZone is not null);
        RuleForEach(x => x.ReminderLeads).Must(m => ReminderLeadsExtensions.AllMinutes.Contains(m));
    }
}
