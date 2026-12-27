using Application.Interfaces.Data;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.GetBlockedUsers;

public class GetBlockedUsersQueryHandler(IUserData data) : IRequestHandler<GetBlockedUsersQuery, Either<Error, GetBlockedUsersQuery.Blocked[]>>
{
    public async Task<Either<Error, GetBlockedUsersQuery.Blocked[]>> Handle(GetBlockedUsersQuery query, CancellationToken cancellationToken)
        => await data.UserBlocks.Where(b => b.BlockerId == query.AuthorizeData.UserId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new GetBlockedUsersQuery.Blocked(b.BlockedId, b.Blocked.UserName, b.Blocked.ProfilePicturePath, b.CreatedAt))
            .ToArrayAsync(cancellationToken);
}
