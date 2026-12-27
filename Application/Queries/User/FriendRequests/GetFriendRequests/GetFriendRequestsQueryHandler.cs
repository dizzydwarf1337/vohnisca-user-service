using Application.Core.Responses;
using Application.Interfaces.Data;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.FriendRequests.GetFriendRequests;

public class GetFriendRequestsQueryHandler(IUserData data)
    : IRequestHandler<GetFriendRequestsQuery, Either<Error, PaginationResponse<GetFriendRequestsQuery.FriendRequest>>>
{
    public async Task<Either<Error, PaginationResponse<GetFriendRequestsQuery.FriendRequest>>> Handle(GetFriendRequestsQuery query, CancellationToken cancellationToken)
        => await data.FriendRequests.AsNoTracking()
            .Where(r => r.SentTo == query.AuthorizeData.UserId && r.Status != FriendRequestStatus.Deleted
                && r.Status != FriendRequestStatus.Cancelled
                && (!query.OnlyPending || r.Status == FriendRequestStatus.Pending))
            .OrderByDescending(r => r.Status == FriendRequestStatus.Pending).ThenByDescending(r => r.SentAt).ThenBy(r => r.Id)
            .Select(r => new GetFriendRequestsQuery.FriendRequest(
                r.Id, r.SentBy, r.SentByUser.UserName, r.SentByUser.ProfilePicturePath, r.Status, r.SentAt, r.StatusChangedAt))
            .ToPageAsync(query.Pagination, cancellationToken);
}
