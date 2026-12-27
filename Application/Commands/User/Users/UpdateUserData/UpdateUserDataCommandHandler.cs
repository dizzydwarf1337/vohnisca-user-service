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

namespace Application.Commands.User.Users.UpdateUserData;

public class UpdateUserDataCommandHandler : IRequestHandler<UpdateUserDataCommand, Either<Error, Unit>>
{
    private readonly IUserData _data;
    private readonly IBlobStorage _blobStorage;
    private readonly IPublishEndpoint _publishEndpoint;

    public UpdateUserDataCommandHandler(IUserData data, IBlobStorage blobStorage,
        IPublishEndpoint publishEndpoint)
    {
        _data = data;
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
            .BindAsync(u => Save(u, cancellationToken));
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
        // As a friend request finds people by it: "Lira" and "lira" would be one and the same.
        var name = userName.Trim().ToLower();
        var userNameExists = await _data.Users.AnyAsync(x => x.UserName.ToLower() == name && x.Id != userId, token);

        return userNameExists
            ? Refusal.NameTaken
            : Unit.Default;
    }

    private async Task<Either<Error, Domain.Models.Users.User>> GetUser(Guid userId, CancellationToken token)
    {
        return await _data.Users.FirstOrDefaultAsync(u => u.Id == userId, token) is { } user
            ? user
            : Refusal.UserNotFound;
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
                return Refusal.LibraryPortrait;
            return user.SetProfilePicture(url);
        }
        if (request.UserData.ProfilePicture is null or { Length: 0 })
            return user;

        if (!ImageUploads.PreparedPicture.Valid(request.UserData.ProfilePicture,
                request.UserData.ProfilePictureContentType))
            return Refusal.NotOptimized;

        using var stream = new MemoryStream(request.UserData.ProfilePicture);

        return await _blobStorage.SaveFileAsync(new BlobUploadRequest(
                Key: $"avatars/{user.Id}-{Guid.NewGuid()}",
                Content: stream,
                ContentType: request.UserData.ProfilePictureContentType ?? "image/jpeg"
            ), token)
            .BindAsync(uri => user.SetProfilePicture(uri.ToString()));
    }

    // The event goes out with the save (the bus outbox), so it comes first.
    private async Task<Either<Error, Unit>> Save(Domain.Models.Users.User user, CancellationToken token)
    {
        await _publishEndpoint.Publish(new UserProfileDataChangedEvent(user.Id, user.UserName, user.ProfilePicturePath,
            user.UserSettings.IsPrivate), token);
        await _data.SaveChangesAsync(token);

        return Unit.Default;
    }
}