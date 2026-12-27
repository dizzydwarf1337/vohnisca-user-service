using Application.Events;
using Application.Interfaces.Data;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Users.CreateUserData;

public class CreateUserDataCommandHandler(IUserData data, IPublishEndpoint publishEndpoint) : IRequestHandler<CreateUserDataCommand, Either<Error, Unit>>
{
    private const int LongestName = 50;

    public async Task<Either<Error, Unit>> Handle(CreateUserDataCommand command, CancellationToken cancellationToken)
    {
        // The registration brought again is done already.
        if (await data.Users.AnyAsync(u => u.Id == command.UserId, cancellationToken))
            return Unit.Default;

        var name = await FreeName(command.UserName.Trim(), command.UserId, cancellationToken);
        return await Domain.Models.Users.User.Create(name, command.UserMail, "", command.UserId)
            .Bind(u => u.Activate())
            .BindAsync(u => Save(u, command.UserName, cancellationToken));
    }

    // Names aren't unique at the registration, and here they are.
    private async Task<string> FreeName(string wanted, Guid id, CancellationToken ct)
    {
        var name = wanted.Length > LongestName ? wanted[..LongestName] : wanted;
        for (var digits = 4; await data.Users.AnyAsync(u => u.UserName.ToLower() == name.ToLower(), ct) && digits <= 32; digits += 4)
        {
            var end = $"-{id.ToString("N")[..digits]}";
            name = wanted[..Math.Min(wanted.Length, LongestName - end.Length)] + end;
        }
        return name;
    }

    private async Task<Either<Error, Unit>> Save(Domain.Models.Users.User user, string registered, CancellationToken ct)
    {
        data.Users.Add(user);
        await data.SaveChangesAsync(ct);
        // The other services took the name of the registration.
        if (user.UserName != registered)
            await publishEndpoint.Publish(new UserProfileDataChangedEvent(user.Id, user.UserName, user.ProfilePicturePath, user.UserSettings.IsPrivate), ct);
        return Unit.Default;
    }
}
