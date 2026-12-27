using FluentValidation;

namespace Application.Commands.User.Settings.UpdateSettings;

public class UpdateSettingsCommandValidator : AbstractValidator<UpdateSettingsCommand>
{
    public UpdateSettingsCommandValidator() => RuleFor(x => x.FriendRequests).IsInEnum();
}
