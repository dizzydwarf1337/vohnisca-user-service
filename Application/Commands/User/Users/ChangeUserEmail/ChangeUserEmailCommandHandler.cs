using Application.Interfaces.Data;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Users.ChangeUserEmail;

public class ChangeUserEmailCommandHandler(IUserData data) : IRequestHandler<ChangeUserEmailCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(ChangeUserEmailCommand command, CancellationToken cancellationToken)
    {
        var user = await data.Users.FirstOrDefaultAsync(u => u.Id == command.UserId, cancellationToken);
        if (user is null)
            return Refusal.UserNotFound;
        if (string.Equals(user.Email, command.UserMail, StringComparison.OrdinalIgnoreCase))
            return Unit.Default;

        return await user.UpdateEmail(command.UserMail).BindAsync(async _ =>
        {
            await data.SaveChangesAsync(cancellationToken);
            return Prelude.Right<Error, Unit>(Unit.Default);
        });
    }
}
