using Application.Events;
using Application.Interfaces.Storage;
using Domain.Interfaces.Users;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Users.UpdateUserData;

public class UpdateUserDataCommandHandler : IRequestHandler<UpdateUserDataCommand, Either<Error, Unit>>
{
    private readonly IUserRepository _userRepository;
    private readonly IBlobStorage _blobStorage;
    private readonly IPublishEndpoint _publishEndpoint;

    public UpdateUserDataCommandHandler(IUserRepository userRepository, IBlobStorage blobStorage,
        IPublishEndpoint publishEndpoint)
    {
        _userRepository = userRepository;
        _blobStorage = blobStorage;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Either<Error, Unit>> Handle(UpdateUserDataCommand command, CancellationToken cancellationToken)
    {
        string? previous = null;
        var result = await CheckUserName(command.UserData.UserName, command.AuthorizeData.UserId, cancellationToken)
            .BindAsync(_ => GetUser(command.AuthorizeData.UserId, cancellationToken))
            .BindAsync(u =>
            {
                if (command.UserData.ProfilePicture is { Length: > 0 } || command.UserData.LibraryImageUrl != null)
                    previous = u.ProfilePicturePath;
                return UploadProfilePicture(command, u, cancellationToken);
            })
            .BindAsync(u => u.UpdateUserData(command.UserData.UserName, command.UserData.Bio))
            .BindAsync(u => u.SetProfileVisibility(command.UserData.IsPrivate))
            .BindAsync(u => _userRepository.UpdateAsync(u, cancellationToken))
            .BindAsync(u => Publish(u, cancellationToken));
        if (result.IsRight && Uri.TryCreate(previous, UriKind.Absolute, out var previousUri))
        {
            var key = previousUri.AbsolutePath.TrimStart('/');
            if (key.StartsWith($"avatars/{command.AuthorizeData.UserId}-", StringComparison.Ordinal))
                await _blobStorage.DeleteFileAsync(key, cancellationToken);
        }
        return result;
    }

    private async Task<Either<Error, Unit>> CheckUserName(string userName, Guid userId, CancellationToken token)
    {
        var userNameExists =
            await _userRepository.GetAllEntities()
                .AnyAsync(x => string.Equals(x.UserName, userName.Trim()) && x.Id != userId, token);

        return userNameExists
            ? Error.New("Username already taken")
            : Unit.Default;
    }

    private async Task<Either<Error, Domain.Models.Users.User>> GetUser(Guid userId, CancellationToken token)
    {
        return await _userRepository.GetByIdAsync(userId, token)
            .ToEitherAsync(Error.New("User not found"));
    }

    private async Task<Either<Error, Domain.Models.Users.User>> UploadProfilePicture(
        UpdateUserDataCommand request,
        Domain.Models.Users.User user,
        CancellationToken token)
    {
        if (request.UserData.LibraryImageUrl is { } url)
        {
            if (request.UserData.ProfilePicture != null ||
                !ImageUploads.PreparedPicture.LibraryUrl(url, Environment.GetEnvironmentVariable("R2_PUBLIC_BASE_URL")))
                return Error.New("Invalid library portrait.");
            return user.SetProfilePicture(url);
        }
        if (request.UserData.ProfilePicture is null or { Length: 0 })
            return user;

        if (!ImageUploads.PreparedPicture.Valid(request.UserData.ProfilePicture,
                request.UserData.ProfilePictureContentType))
            return Error.New("Expected a single optimized WebP avatar from the gateway.");

        using var stream = new MemoryStream(request.UserData.ProfilePicture);

        return await _blobStorage.SaveFileAsync(new BlobUploadRequest(
                Key: $"avatars/{user.Id}-{Guid.NewGuid()}",
                Content: stream,
                ContentType: request.UserData.ProfilePictureContentType ?? "image/jpeg"
            ), token)
            .BindAsync(uri => user.SetProfilePicture(uri.ToString()));
    }

    private async Task<Either<Error, Unit>> Publish(Domain.Models.Users.User user, CancellationToken token)
    {
        await _publishEndpoint.Publish(new UserProfileDataChangedEvent(user.Id, user.UserName, user.ProfilePicturePath,
            user.UserSettings.IsPrivate), token);

        return Unit.Default;
    }
}