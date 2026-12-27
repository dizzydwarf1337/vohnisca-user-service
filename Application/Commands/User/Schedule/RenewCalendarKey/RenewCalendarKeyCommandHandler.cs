using Application.Interfaces.Data;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Commands.User.Schedule.RenewCalendarKey;

public class RenewCalendarKeyCommandHandler(IUserData data) : IRequestHandler<RenewCalendarKeyCommand, Either<Error, string>>
{
    public async Task<Either<Error, string>> Handle(RenewCalendarKeyCommand command, CancellationToken cancellationToken)
    {
        if (await data.Users.FirstOrDefaultAsync(u => u.Id == command.AuthorizeData.UserId, cancellationToken) is not { } user)
            return Refusal.MeNotFound;
        var key = user.RenewCalendarKey();
        await data.SaveChangesAsync(cancellationToken);
        return key;
    }
}
