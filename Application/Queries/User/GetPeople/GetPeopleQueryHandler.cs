using Application.Interfaces.Data;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.GetPeople;

public class GetPeopleQueryHandler(IUserData data) : IRequestHandler<GetPeopleQuery, Either<Error, GetPeopleQuery.Person[]>>
{
    public async Task<Either<Error, GetPeopleQuery.Person[]>> Handle(GetPeopleQuery query, CancellationToken cancellationToken)
        => await data.Users.AsNoTracking()
            .Where(u => query.Ids.Contains(u.Id) && u.UserSettings.Status != UserStatus.Deleted)
            .Select(u => new GetPeopleQuery.Person(u.Id, u.UserName, u.ProfilePicturePath))
            .ToArrayAsync(cancellationToken);
}
