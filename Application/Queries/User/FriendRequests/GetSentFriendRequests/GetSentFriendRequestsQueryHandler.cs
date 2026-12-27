using Application.Core.Responses;
using Application.Interfaces.Data;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.FriendRequests.GetSentFriendRequests;

public class GetSentFriendRequestsQueryHandler(IUserData data)
    : IRequestHandler<GetSentFriendRequestsQuery, Either<Error, PaginationResponse<GetSentFriendRequestsQuery.FriendRequest>>>
{
    public async Task<Either<Error, PaginationResponse<GetSentFriendRequestsQuery.FriendRequest>>> Handle(GetSentFriendRequestsQuery query, CancellationToken cancellationToken)
        => await data.FriendRequests.AsNoTracking()
            .Where(r => r.SentBy == query.AuthorizeData.UserId && r.Status != FriendRequestStatus.Deleted
                && (!query.OnlyPending || r.Status == FriendRequestStatus.Pending))
            .OrderByDescending(r => r.Status == FriendRequestStatus.Pending).ThenByDescending(r => r.SentAt).ThenBy(r => r.Id)
            .Select(r => new GetSentFriendRequestsQuery.FriendRequest(
                r.Id, r.SentTo, r.SentToUser.UserName, r.SentToUser.ProfilePicturePath, r.Status, r.SentAt, r.StatusChangedAt))
            .ToPageAsync(query.Pagination, cancellationToken);
}
