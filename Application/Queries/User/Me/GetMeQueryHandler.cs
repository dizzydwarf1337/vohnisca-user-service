using Domain.Common;
using Domain.Interfaces.Notifications;
using Domain.Interfaces.Users;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Me;

public class GetMeQueryHandler : IRequestHandler<GetMeQuery, Either<Error, GetMeQuery.Result>>
{
    private readonly IUserRepository _repository;
    private readonly INotificationRepository _notifications;

    public GetMeQueryHandler(IUserRepository repository, INotificationRepository notifications)
    {
        _repository = repository;
        _notifications = notifications;
    }

    public async Task<Either<Error, GetMeQuery.Result>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        var hasUnread = await _notifications.Of(request.AuthorizeData.UserId).AnyAsync(n => !n.IsRead, cancellationToken);
        return await _repository.GetByIdAsync(request.AuthorizeData.UserId, cancellationToken)
            .ToEitherAsync(Refusal.MeNotFound)
            .Bind(u => u.Seen().ToAsync())
            .Map(u => FillUserData(u, hasUnread));
    }

    private GetMeQuery.Result FillUserData(Domain.Models.Users.User user, bool hasUnreadNotifications)
    {
        return new GetMeQuery.Result(
            user.Id,
            user.UserName,
            user.Email,
            user.Bio,
            user.ProfilePicturePath,
            user.CreatedAt,
            user.UserSettings.IsPrivate,
            hasUnreadNotifications,
            user.Chats.Any(c => c.Messages.Any(m => m.ReadStatuses.All(rs => rs.UserId != user.Id))),
            user.Friends.Count(x => x.LastSeenAt > DateTime.UtcNow.AddMinutes(-5))
        );
    }
}