using Application.Core.Extensions;
using Application.Events;
using Domain.Common;
using Domain.Interfaces.Users;
using Domain.Models.Users;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.FriendRequests.AcceptFriendRequest;

public class AcceptFriendRequestCommandHandler : IRequestHandler<AcceptFriendRequestCommand, Either<Error, Unit>>
{
    private readonly IFriendRequestRepository _friendRequestRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPublishEndpoint _publishEndpoint;

    public AcceptFriendRequestCommandHandler(IFriendRequestRepository friendRequestRepository,
        IUserRepository userRepository, IPublishEndpoint publishEndpoint)
    {
        _friendRequestRepository = friendRequestRepository;
        _userRepository = userRepository;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Either<Error, Unit>> Handle(AcceptFriendRequestCommand request,
        CancellationToken cancellationToken)
    {
        return await GetFriendRequest(request.Id, request.AuthorizeData.UserId, cancellationToken)
            .BindAsync(fr => fr.Accept())
            .BindAsync(fr => _friendRequestRepository.UpdateAsync(fr, cancellationToken))
            .BindAsync(fr => AddFriends(fr.SentBy, fr.SentTo, cancellationToken));
    }

    private async Task<Either<Error, FriendRequest>> GetFriendRequest(Guid id, Guid userId, CancellationToken token)
    {
        var request = (await _friendRequestRepository.GetByIdAsync(id, token)).Value();

        if (request == null)
            return Refusal.RequestNotFound("Friend request does not exist");
        if (request.Status != FriendRequestStatus.Pending)
            return Refusal.RequestDecided("Request was accepted or rejected");
        if (request.SentTo != userId)
            return Refusal.RequestNotFound("Friend request not found");

        return request;
    }

    private async Task<Either<Error, Unit>> AddFriends(Guid firstId, Guid secondId, CancellationToken token)
    {
        var firstUser = await _userRepository.GetAllEntities().Include(x => x.Friends)
            .FirstOrDefaultAsync(x => x.Id == firstId, token);
        var secondUser = await _userRepository.GetAllEntities().Include(x => x.Friends)
            .FirstOrDefaultAsync(x => x.Id == secondId, token);

        if (firstUser == null || secondUser == null)
            return Refusal.FriendNotAdded;

        return await firstUser.AddFriend(secondUser)
            .BindAsync(_ => _userRepository.UpdateAsync(firstUser, token))
            .BindAsync(_ => Publish(firstId, secondId, token));
    }

    private async Task<Either<Error, Unit>> Publish(Guid firstUserId, Guid secondUserId, CancellationToken token)
    {
        await _publishEndpoint.Publish(new FriendAddedEvent(firstUserId, secondUserId), token);
        return Unit.Default;
    }
}