using Application.Core.Storage;
using Application.Events;
using Application.Interfaces.Data;
using Application.Interfaces.Storage;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Users.DeleteProfilePicture;

public class DeleteProfilePictureCommandHandler : IRequestHandler<DeleteProfilePictureCommand, Either<Error, Unit>>
{
    private readonly IUserData _data;
    private readonly IBlobStorage _blobStorage;
    private readonly IPublishEndpoint _publishEndpoint;

    public DeleteProfilePictureCommandHandler(IUserData data, IBlobStorage blobStorage,
        IPublishEndpoint publishEndpoint)
    {
        _data = data;
        _blobStorage = blobStorage;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Either<Error, Unit>> Handle(DeleteProfilePictureCommand command,
        CancellationToken cancellationToken)
    {
        return await GetUser(command.AuthorizeData.UserId, cancellationToken)
            .BindAsync(u => DeleteProfilePicture(u, cancellationToken))
            .BindAsync(u => Save(u, cancellationToken));
    }

    private async Task<Either<Error, Domain.Models.Users.User>> GetUser(Guid userId, CancellationToken token)
    {
        return await _data.Users.FirstOrDefaultAsync(u => u.Id == userId, token) is { } user
            ? user
            : Refusal.UserNotFound;
    }

    private async Task<Either<Error, Domain.Models.Users.User>> DeleteProfilePicture(Domain.Models.Users.User user,
        CancellationToken token)
    {
        if (!Uri.TryCreate(user.ProfilePicturePath, UriKind.Absolute, out var uri) ||
            !uri.AbsolutePath.TrimStart('/').StartsWith($"avatars/{user.Id}-", StringComparison.Ordinal))
            return user.SetProfilePicture(string.Empty);

        return await _blobStorage.DeleteFileAsync(StorageFileKey.ExtractKeyFromUrl(user.ProfilePicturePath), token)
            .MapAsync(_ => user)
            .BindAsync(u => u.SetProfilePicture(string.Empty));
    }

    private async Task<Either<Error, Unit>> Save(Domain.Models.Users.User user, CancellationToken token)
    {
        await _publishEndpoint.Publish(new UserProfileDataChangedEvent(user.Id, user.UserName, user.ProfilePicturePath,
            user.UserSettings.IsPrivate), token);
        await _data.SaveChangesAsync(token);

        return Unit.Default;
    }
}