using Application.Interfaces.Data;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Schedule.GetCalendarKey;

public class GetCalendarKeyQueryHandler(IUserData data) : IRequestHandler<GetCalendarKeyQuery, Either<Error, string>>
{
    public async Task<Either<Error, string>> Handle(GetCalendarKeyQuery query, CancellationToken cancellationToken)
        => await data.Users.Where(u => u.Id == query.AuthorizeData.UserId).Select(u => u.CalendarKey).FirstOrDefaultAsync(cancellationToken) ?? "";
}
